using BLL.Infrastructure.Employees;
using DAL;
using Helper.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Tests
{
    /// <summary>The field groups of plan section 4.5: who keeps which group, and which views are logged.</summary>
    [Collection(DatabaseCollection.Name)]
    public sealed class FieldGroupFilterTests
    {
        private readonly TestDatabase _db;

        public FieldGroupFilterTests(TestDatabase db)
        {
            _db = db;
        }

        public sealed class FileModel
        {
            [FieldGroup("Job")]
            public string? Department { get; set; } = "HR";

            [FieldGroup("Identity")]
            public string? NationalId { get; set; } = "29001011234567";

            [FieldGroup("Bank")]
            public string? Iban { get; set; } = "EG380019000500000000263180002";

            [FieldGroup("CostRate")]
            public decimal? HourlyCost { get; set; } = 12.5m;
        }

        [Fact]
        public async Task The_employee_keeps_their_own_identity_and_bank_and_each_view_is_logged()
        {
            var staff = _db.Org.Employees["Staff"];
            var model = await ApplyAsync(new TestCurrentUser { UserId = _db.Org.Users["Staff"] }, new FileModel(), staff);

            Assert.Equal(("HR", "29001011234567", "EG380019000500000000263180002", (decimal?)null),
                (model.Department, model.NationalId, model.Iban, model.HourlyCost));
            Assert.Equal(["Bank", "Identity"], await NewLogsAsync(staff));
        }

        [Fact]
        public async Task A_manager_gets_the_job_data_only_and_nothing_is_logged()
        {
            var staff = _db.Org.Employees["Staff"];
            var model = await ApplyAsync(new TestCurrentUser { UserId = _db.Org.Users["Manager"] }, new FileModel(), staff);

            Assert.Equal(("HR", (string?)null, (string?)null, (decimal?)null), (model.Department, model.NationalId, model.Iban, model.HourlyCost));
            Assert.Empty(await NewLogsAsync(staff));
        }

        [Theory]
        [InlineData(Permission.HrEmployee.ViewSensitive, true, true, false)]
        [InlineData(Permission.HrPayroll.View, false, true, false)]
        [InlineData(Permission.HrCostRate.View, false, false, true)]
        public async Task Each_permission_opens_its_groups(string permission, bool identity, bool bank, bool costRate)
        {
            var other = _db.Org.Employees["Other"];
            var user = new TestCurrentUser { UserId = _db.Org.Users["HrUser"], Permissions = [permission] };

            var model = await ApplyAsync(user, new FileModel(), other);

            Assert.Equal((identity, bank, costRate), (model.NationalId != null, model.Iban != null, model.HourlyCost != null));
            var expectedLogs = new[] { (bank, "Bank"), (identity, "Identity") }.Where(x => x.Item1).Select(x => x.Item2);
            Assert.Equal(expectedLogs, await NewLogsAsync(other));
        }

        [Fact]
        public async Task A_shown_group_without_a_value_is_not_logged()
        {
            var manager = _db.Org.Employees["Manager"];
            var user = new TestCurrentUser { UserId = _db.Org.Users["Manager"] };

            await ApplyAsync(user, new FileModel { NationalId = null, Iban = null }, manager);

            Assert.Empty(await NewLogsAsync(manager));
        }

        private long _lastLogId;

        private async Task<FileModel> ApplyAsync(TestCurrentUser user, FileModel model, int employeeId)
        {
            await using (var request = _db.Request(new TestCurrentUser()))
                _lastLogId = await request.ServiceProvider.GetRequiredService<Context>().SensitiveViewLogs.MaxAsync(l => (long?)l.Id) ?? 0;

            await using var scope = _db.Request(user);
            await scope.ServiceProvider.GetRequiredService<IFieldGroupFilter>().ApplyAsync(model, employeeId);
            return model;
        }

        /// <summary>The groups logged for the employee since the last ApplyAsync, sorted.</summary>
        private async Task<List<string>> NewLogsAsync(int employeeId)
        {
            await using var request = _db.Request(new TestCurrentUser());
            return await request.ServiceProvider.GetRequiredService<Context>().SensitiveViewLogs
                .Where(l => l.Id > _lastLogId && l.EmployeeId == employeeId)
                .Select(l => l.FieldGroup).OrderBy(g => g).ToListAsync();
        }
    }
}
