using System;
using System.Diagnostics;
using System.Linq;
using ContosoExpense.Web.Data;
using ContosoExpense.Web.Models;
using ContosoExpense.Web.Models.ViewModels;
using ContosoExpense.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContosoExpense.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ContosoDbContext _db;
        private readonly ICurrentUserService _user;

        public HomeController(ContosoDbContext db, ICurrentUserService user)
        {
            _db = db;
            _user = user;
        }

        public IActionResult Index()
        {
            var me = _user.Current;
            if (me == null) return View("NoUser");

            var vm = new DashboardViewModel { Current = me };
            var yearStart = new DateTime(DateTime.UtcNow.Year, 1, 1);

            if (me.Role == UserRole.Employee)
            {
                var mine = _db.Expenses.Where(e => e.EmployeeId == me.Id);
                vm.DraftCount = mine.Count(e => e.Status == ExpenseStatus.Draft);
                vm.InReviewCount = mine.Count(e => e.Status == ExpenseStatus.Submitted
                                                || e.Status == ExpenseStatus.ManagerApproved);
                vm.ApprovedCount = mine.Count(e => e.Status == ExpenseStatus.FinanceApproved);
                vm.RejectedCount = mine.Count(e => e.Status == ExpenseStatus.ManagerRejected
                                               || e.Status == ExpenseStatus.FinanceRejected);
                vm.TotalReimbursedYtd = mine
                    .Where(e => e.Status == ExpenseStatus.FinanceApproved
                                && (e.DecidedAt ?? e.SubmittedAt ?? e.CreatedAt) >= yearStart)
                    .Select(e => e.Amount)
                    .AsEnumerable()
                    .Sum();
                vm.RecentExpenses = mine.OrderByDescending(e => e.CreatedAt).Take(5).ToList();
            }
            else if (me.Role == UserRole.Manager)
            {
                var reportIds = _db.Users.Where(u => u.ManagerId == me.Id).Select(u => u.Id).ToList();
                var fromReports = _db.Expenses.Where(e => reportIds.Contains(e.EmployeeId));
                vm.PendingManagerCount = fromReports.Count(e => e.Status == ExpenseStatus.Submitted);
                vm.ApprovedCount = fromReports.Count(e => e.Status == ExpenseStatus.FinanceApproved
                                                       || e.Status == ExpenseStatus.ManagerApproved);
                vm.RejectedCount = fromReports.Count(e => e.Status == ExpenseStatus.ManagerRejected
                                                       || e.Status == ExpenseStatus.FinanceRejected);
                vm.ActionItems = fromReports
                    .Include(e => e.Employee)
                    .Where(e => e.Status == ExpenseStatus.Submitted)
                    .OrderBy(e => e.SubmittedAt)
                    .Take(5).ToList();
            }
            else if (me.Role == UserRole.Finance)
            {
                vm.PendingFinanceCount = _db.Expenses.Count(e => e.Status == ExpenseStatus.ManagerApproved);
                vm.ApprovedCount = _db.Expenses.Count(e => e.Status == ExpenseStatus.FinanceApproved);
                vm.RejectedCount = _db.Expenses.Count(e => e.Status == ExpenseStatus.ManagerRejected
                                                        || e.Status == ExpenseStatus.FinanceRejected);
                vm.TotalReimbursedYtd = _db.Expenses
                    .Where(e => e.Status == ExpenseStatus.FinanceApproved
                                && (e.DecidedAt ?? e.SubmittedAt ?? e.CreatedAt) >= yearStart)
                    .Select(e => e.Amount)
                    .AsEnumerable()
                    .Sum();
                vm.ActionItems = _db.Expenses
                    .Include(e => e.Employee)
                    .Where(e => e.Status == ExpenseStatus.ManagerApproved)
                    .OrderBy(e => e.SubmittedAt)
                    .Take(5).ToList();
            }

            return View(vm);
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
