using BLL.Infrastructure.Employees;
using Helper.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Tests
{
    /// <summary>The scope matrix of plan section 4.3 on the seeded people (OrgData).</summary>
    [Collection(DatabaseCollection.Name)]
    public sealed class EmployeeScopeTests
    {
        private readonly TestDatabase _db;

        public EmployeeScopeTests(TestDatabase db)
        {
            _db = db;
        }

        public static TheoryData<string, string[]> Matrix => new()
        {
            { "Staff", ["Staff"] },
            { "Manager", ["Manager", "Staff"] },
            { "ManagerAbove", ["ManagerAbove", "Manager", "Staff"] },
            { "DeptHead", ["DeptHead", "SectorHead", "Manager", "Staff"] },
            { "SectorHead", ["SectorHead", "DeptHead", "Manager", "Staff"] },
            { "Other", ["Other"] },
            { "NoFileUser", [] },
        };

        [Theory]
        [MemberData(nameof(Matrix))]
        public async Task Each_relationship_sees_exactly_its_employees(string viewer, string[] expected)
        {
            var user = new TestCurrentUser { UserId = _db.Org.Users[viewer] };

            var (list, single) = await ReadAsync(user);

            Assert.Equal(Ids(expected), list);
            Assert.Equal(list, single);
        }

        [Fact]
        public async Task ViewAll_and_System_Admin_see_everyone()
        {
            var everyone = Ids(OrgData.People);
            var viewAll = new TestCurrentUser { UserId = _db.Org.Users["HrUser"], Permissions = [Permission.HrEmployee.ViewAll] };
            var admin = new TestCurrentUser { UserId = _db.Org.Users["NoFileUser"], IsSystemAdmin = true };

            foreach (var user in new[] { viewAll, admin })
            {
                var (list, single) = await ReadAsync(user);
                Assert.Equal(everyone, list);
                Assert.Equal(everyone, single);
            }
        }

        [Fact]
        public async Task HrEmployee_List_alone_does_not_widen_the_scope()
        {
            var user = new TestCurrentUser { UserId = _db.Org.Users["Staff"], Permissions = [Permission.HrEmployee.List] };

            var (list, _) = await ReadAsync(user);

            Assert.Equal(Ids(["Staff"]), list);
        }

        [Fact]
        public async Task Without_a_signed_in_user_nobody_is_seen()
        {
            var (list, single) = await ReadAsync(new TestCurrentUser());

            Assert.Empty(list);
            Assert.Empty(single);
        }

        /// <summary>The list of Employees() and the one-by-one CanViewAsync over every seeded employee.</summary>
        private async Task<(List<int> List, List<int> Single)> ReadAsync(TestCurrentUser user)
        {
            await using var request = _db.Request(user);
            var scope = request.ServiceProvider.GetRequiredService<IEmployeeScope>();
            var list = (await scope.Employees().Select(e => e.Id).ToListAsync()).Order().ToList();
            var single = new List<int>();
            foreach (var id in _db.Org.Employees.Values.Order())
            {
                if (await scope.CanViewAsync(id))
                    single.Add(id);
            }
            return (list, single);
        }

        private List<int> Ids(IEnumerable<string> names) => names.Select(name => _db.Org.Employees[name]).Order().ToList();
    }
}
