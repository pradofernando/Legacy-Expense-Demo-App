using System;
using System.Linq;
using System.Threading.Tasks;
using ContosoExpense.Web.Data;
using ContosoExpense.Web.Models;
using ContosoExpense.Web.Models.ViewModels;
using ContosoExpense.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContosoExpense.Web.Controllers
{
    public class ApprovalsController : Controller
    {
        private readonly ContosoDbContext _db;
        private readonly ICurrentUserService _user;

        public ApprovalsController(ContosoDbContext db, ICurrentUserService user)
        {
            _db = db;
            _user = user;
        }

        // GET: /Approvals/Manager
        public IActionResult Manager()
        {
            var me = _user.Current;
            if (me == null || me.Role != UserRole.Manager) return StatusCode(403);

            // Manager sees expenses from their direct reports awaiting manager review
            var reportIds = _db.Users.Where(u => u.ManagerId == me.Id).Select(u => u.Id).ToList();
            var items = _db.Expenses
                .Include(e => e.Employee)
                .Where(e => reportIds.Contains(e.EmployeeId) && e.Status == ExpenseStatus.Submitted)
                .OrderBy(e => e.SubmittedAt)
                .ToList();

            ViewBag.PageTitle = "Manager approval queue";
            return View("Queue", items);
        }

        // GET: /Approvals/Finance
        public IActionResult Finance()
        {
            var me = _user.Current;
            if (me == null || me.Role != UserRole.Finance) return StatusCode(403);

            var items = _db.Expenses
                .Include(e => e.Employee)
                .Where(e => e.Status == ExpenseStatus.ManagerApproved)
                .OrderBy(e => e.SubmittedAt)
                .ToList();

            ViewBag.PageTitle = "Finance review queue";
            return View("Queue", items);
        }

        // GET: /Approvals/Review/5
        public IActionResult Review(int id)
        {
            var expense = _db.Expenses
                .Include(e => e.Employee)
                .Include(e => e.Receipts)
                .Include(e => e.Actions).ThenInclude(a => a.Reviewer)
                .FirstOrDefault(e => e.Id == id);

            if (expense == null) return NotFound();
            var me = _user.Current;
            if (me == null || !CanReview(me, expense)) return StatusCode(403);

            return View(new ApprovalDecisionViewModel { ExpenseId = expense.Id, Expense = expense });
        }

        // POST: /Approvals/Approve/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string comment)
        {
            var me = _user.Current;
            var expense = await _db.Expenses.FirstOrDefaultAsync(e => e.Id == id);
            if (expense == null) return NotFound();
            if (me == null || !CanReview(me, expense)) return StatusCode(403);

            if (string.IsNullOrWhiteSpace(comment)) comment = "Approved.";

            if (me.Role == UserRole.Manager && expense.Status == ExpenseStatus.Submitted)
            {
                expense.Status = ExpenseStatus.ManagerApproved;
                expense.ManagerComment = comment;
            }
            else if (me.Role == UserRole.Finance && expense.Status == ExpenseStatus.ManagerApproved)
            {
                expense.Status = ExpenseStatus.FinanceApproved;
                expense.FinanceComment = comment;
                expense.DecidedAt = DateTime.UtcNow;
            }
            else
            {
                return BadRequest("Not in a reviewable state for your role.");
            }

            _db.ApprovalActions.Add(new ApprovalAction
            {
                ExpenseId = expense.Id,
                ReviewerId = me.Id,
                ReviewerRole = me.Role,
                Action = ApprovalActionType.Approve,
                Comment = comment,
                ActedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            TempData["Toast"] = $"Expense #{expense.Id} approved.";

            return RedirectToAction(me.Role == UserRole.Manager ? nameof(Manager) : nameof(Finance));
        }

        // POST: /Approvals/Reject/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string comment)
        {
            var me = _user.Current;
            var expense = await _db.Expenses.FirstOrDefaultAsync(e => e.Id == id);
            if (expense == null) return NotFound();
            if (me == null || !CanReview(me, expense)) return StatusCode(403);

            if (string.IsNullOrWhiteSpace(comment))
            {
                TempData["Toast"] = "A reason is required to reject.";
                return RedirectToAction(nameof(Review), new { id });
            }

            if (me.Role == UserRole.Manager && expense.Status == ExpenseStatus.Submitted)
            {
                expense.Status = ExpenseStatus.ManagerRejected;
                expense.ManagerComment = comment;
                expense.DecidedAt = DateTime.UtcNow;
            }
            else if (me.Role == UserRole.Finance && expense.Status == ExpenseStatus.ManagerApproved)
            {
                expense.Status = ExpenseStatus.FinanceRejected;
                expense.FinanceComment = comment;
                expense.DecidedAt = DateTime.UtcNow;
            }
            else
            {
                return BadRequest("Not in a reviewable state for your role.");
            }

            _db.ApprovalActions.Add(new ApprovalAction
            {
                ExpenseId = expense.Id,
                ReviewerId = me.Id,
                ReviewerRole = me.Role,
                Action = ApprovalActionType.Reject,
                Comment = comment,
                ActedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            TempData["Toast"] = $"Expense #{expense.Id} rejected.";

            return RedirectToAction(me.Role == UserRole.Manager ? nameof(Manager) : nameof(Finance));
        }

        private static bool CanReview(User me, Expense expense)
        {
            if (me.Role == UserRole.Manager && expense.Status == ExpenseStatus.Submitted) return true;
            if (me.Role == UserRole.Finance && expense.Status == ExpenseStatus.ManagerApproved) return true;
            return false;
        }
    }
}
