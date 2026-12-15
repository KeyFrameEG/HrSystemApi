using BLL.Infrastructure.Employees;
using DAL;
using DAL.Entities.Employees;
using DAL.Entities.Settings;
using DAL.Seeder;
using Helper.Exceptions;
using Helper.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Tests
{
    [Collection(DatabaseCollection.Name)]
    public sealed class EmployeeRulesTests
    {
        private readonly TestDatabase _db;

        public EmployeeRulesTests(TestDatabase db)
        {
            _db = db;
        }

        [Theory]
        [InlineData("EMP-{0000}", 7, "EMP-0007")]
        [InlineData("EMP-{0000}", 12345, "EMP-12345")]
        [InlineData("{00000}", 42, "00042")]
        [InlineData("HR/{00}/X", 3, "HR/03/X")]
        public void The_code_pads_the_number_to_the_placeholder(string pattern, long number, string expected) =>
            Assert.Equal(expected, EmployeeCodes.Format(pattern, number));

        [Fact]
        public async Task Codes_follow_one_sequence_and_skip_a_code_typed_by_hand()
        {
            await using var request = _db.Request(new TestCurrentUser());
            var codes = request.ServiceProvider.GetRequiredService<IEmployeeCodes>();
            var context = request.ServiceProvider.GetRequiredService<Context>();

            var first = await codes.NextAsync();
            var next = EmployeeCodes.Format("EMP-{0000}", int.Parse(first[4..]) + 1);
            context.Employees.Add(new Employee { Code = next, NameAr = "يدوي", NameEn = "Manual", HireDate = new DateOnly(2025, 1, 1) });
            await context.SaveChangesAsync();
            var second = await codes.NextAsync();

            Assert.Matches("^EMP-\\d{4,}$", first);
            Assert.Equal(EmployeeCodes.Format("EMP-{0000}", int.Parse(first[4..]) + 2), second);
        }

        [Fact]
        public async Task An_employee_s_search_name_is_filled_on_every_save()
        {
            await using var request = _db.Request(new TestCurrentUser());
            var context = request.ServiceProvider.GetRequiredService<Context>();
            var employee = new Employee { Code = "T-Search", NameAr = "فاطمة", NameEn = "Fatma", HireDate = new DateOnly(2025, 1, 1) };
            context.Employees.Add(employee);
            await context.SaveChangesAsync();
            employee.NameAr = "أحمد";
            await context.SaveChangesAsync();

            var found = await context.Employees.Where(e => e.SearchName.Contains(SearchText.Normalize("احمد"))).Select(e => e.Id).ToListAsync();

            Assert.Equal([employee.Id], found);
        }

        [Fact]
        public async Task The_country_follows_the_branch_on_each_day()
        {
            await using var request = _db.Request(new TestCurrentUser());
            var context = request.ServiceProvider.GetRequiredService<Context>();
            var employee = new Employee { Code = "T-Mover", NameAr = "منقول", NameEn = "Mover", ServiceStatus = ServiceStatus.Active, HireDate = new DateOnly(2025, 1, 1) };
            context.Employees.Add(employee);
            await context.SaveChangesAsync();
            context.EmployeeJobRecords.AddRange(
                JobRecord(employee.Id, _db.Org.CairoId, new DateOnly(2025, 1, 1), new DateOnly(2025, 6, 30)),
                JobRecord(employee.Id, _db.Org.RiyadhId, new DateOnly(2025, 7, 1), null));
            await context.SaveChangesAsync();

            var country = request.ServiceProvider.GetRequiredService<IEmployeeCountry>();
            Assert.Null(await country.CountryOnAsync(employee.Id, new DateOnly(2024, 12, 31)));
            Assert.Equal(Countries.Egypt, await country.CountryOnAsync(employee.Id, new DateOnly(2025, 6, 30)));
            Assert.Equal(Countries.Saudi, await country.CountryOnAsync(employee.Id, new DateOnly(2025, 7, 1)));
        }

        [Fact]
        public async Task A_job_record_with_another_company_s_department_branch_or_position_is_refused_on_each_field()
        {
            var record = JobRecord(_db.Org.Employees["Staff"], _db.Org.AlexId, new DateOnly(2026, 1, 1), null);
            record.DepartmentId = _db.Org.D4Id;
            record.PositionId = _db.Org.P1Id;
            record.ManagerEmployeeId = record.EmployeeId;

            var errors = (await Assert.ThrowsAsync<InputValidationException>(() => CheckAsync(record))).Errors;

            Assert.Equal(["departmentId", "locationId", "managerEmployeeId", "positionId"], errors.Keys.Order());
            Assert.Equal("Choose a department of the chosen company.", errors["departmentId"][0]);
            Assert.Equal("Choose a branch of the chosen company.", errors["locationId"][0]);
            Assert.Equal("Choose a position of the chosen department.", errors["positionId"][0]);
        }

        [Fact]
        public async Task A_job_record_within_its_company_passes()
        {
            var record = JobRecord(_db.Org.Employees["Staff"], _db.Org.RiyadhId, new DateOnly(2026, 1, 1), null);
            record.ManagerEmployeeId = _db.Org.Employees["Manager"];

            await CheckAsync(record);
        }

        [Theory]
        [InlineData("ManagerAbove", "Manager")]
        [InlineData("ManagerAbove", "Staff")]
        [InlineData("Manager", "Staff")]
        public async Task A_line_manager_who_reports_to_the_employee_is_refused(string employee, string manager)
        {
            var record = JobRecord(_db.Org.Employees[employee], _db.Org.CairoId, new DateOnly(2026, 1, 1), null);
            record.ManagerEmployeeId = _db.Org.Employees[manager];

            var errors = (await Assert.ThrowsAsync<InputValidationException>(() => CheckAsync(record))).Errors;

            Assert.Equal(["managerEmployeeId"], errors.Keys);
            Assert.Equal("The line manager cannot be one of the employee's reports.", errors["managerEmployeeId"][0]);
        }

        [Fact]
        public async Task A_new_employee_may_have_any_line_manager_in_service()
        {
            var record = JobRecord(0, _db.Org.CairoId, new DateOnly(2026, 1, 1), null);
            record.ManagerEmployeeId = _db.Org.Employees["Staff"];

            await CheckAsync(record);
        }

        [Fact]
        public async Task Going_over_the_headcount_warns_or_is_refused_by_the_setting()
        {
            await using (var warn = _db.Request(new TestCurrentUser()))
            {
                var rule = warn.ServiceProvider.GetRequiredService<IHeadcountRule>();
                Assert.False(await rule.CheckAsync(2, 2));
                Assert.True(await rule.CheckAsync(3, 2));
            }

            await using var block = _db.Request(new TestCurrentUser());
            var context = block.ServiceProvider.GetRequiredService<Context>();
            var row = new HrSetting { Key = SettingKeys.HeadcountOverflow, Value = HeadcountRule.Block, EffectiveFrom = DateOnly.MinValue };
            context.HrSettings.Add(row);
            await context.SaveChangesAsync();
            try
            {
                var rule = block.ServiceProvider.GetRequiredService<IHeadcountRule>();
                Assert.False(await rule.CheckAsync(2, 2));
                var refusal = await Assert.ThrowsAsync<ConflictException>(() => rule.CheckAsync(3, 2));
                Assert.Equal("PositionOverHeadcount", refusal.MessageKey);
            }
            finally
            {
                await context.HrSettings.Where(s => s.Id == row.Id).ExecuteDeleteAsync();
            }
        }

        private EmployeeJobRecord JobRecord(int employeeId, int locationId, DateOnly from, DateOnly? to) => new()
        {
            EmployeeId = employeeId,
            CompanyId = _db.Org.EliteId,
            LocationId = locationId,
            DepartmentId = _db.Org.D2Id,
            PositionId = _db.Org.P2Id,
            GradeId = _db.Org.GradeId,
            EffectiveFrom = from,
            EffectiveTo = to,
        };

        private async Task CheckAsync(EmployeeJobRecord record)
        {
            await using var request = _db.Request(new TestCurrentUser());
            await request.ServiceProvider.GetRequiredService<IJobRecordRules>().CheckAsync(record);
        }
    }
}
