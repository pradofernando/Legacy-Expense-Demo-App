using System.Linq;
using ContosoExpense.Web.Data;
using ContosoExpense.Web.Models;
using ContosoExpense.Web.Models.ViewModels;
using ContosoExpense.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContosoExpense.Web.Controllers
{
    public class HistoryController : Controller
    {
        private readonly ContosoDbContext _db;
        private readonly ICurrentUserService _user;

        public HistoryController(ContosoDbContext db, ICurrentUserService user)
        {
            _db = db;
            _user = user;
        }

        // GET: /History?tab=approved|rejected|all
        public IActionResult Index(string tab = "all")
        {
            var me = _user.Current;
            if (me == null) return RedirectToAction("Index", "Home");

            var q = _db.Expenses
                .Include(e => e.Employee)
                .AsQueryable();

            // Employees only see their own history; managers/finance see everyone's
            if (me.Role == UserRole.Employee)
                q = q.Where(e => e.EmployeeId == me.Id);

            switch ((tab ?? "all").ToLowerInvariant())
            {
                case "approved":
                    q = q.Where(e => e.Status == ExpenseStatus.FinanceApproved);
                    break;
                case "rejected":
                    q = q.Where(e => e.Status == ExpenseStatus.ManagerRejected
                                  || e.Status == ExpenseStatus.FinanceRejected);
                    break;
                default:
                    q = q.Where(e => e.Status == ExpenseStatus.FinanceApproved
                                  || e.Status == ExpenseStatus.ManagerRejected
                                  || e.Status == ExpenseStatus.FinanceRejected);
                    tab = "all";
                    break;
            }

            var items = q.OrderByDescending(e => e.DecidedAt ?? e.SubmittedAt ?? e.CreatedAt).ToList();
            return View(new HistoryViewModel { Tab = tab ?? "all", Items = items });
        }
    }
}
