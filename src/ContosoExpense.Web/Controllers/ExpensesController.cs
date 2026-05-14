using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ContosoExpense.Web.Data;
using ContosoExpense.Web.Models;
using ContosoExpense.Web.Models.ViewModels;
using ContosoExpense.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContosoExpense.Web.Controllers
{
    public class ExpensesController : Controller
    {
        private readonly ContosoDbContext _db;
        private readonly ICurrentUserService _user;
        private readonly IWebHostEnvironment _env;

        public ExpensesController(ContosoDbContext db, ICurrentUserService user, IWebHostEnvironment env)
        {
            _db = db;
            _user = user;
            _env = env;
        }

        // GET: /Expenses or /Expenses/MyExpenses
        public IActionResult Index() => RedirectToAction(nameof(MyExpenses));

        public IActionResult MyExpenses()
        {
            var me = _user.Current;
            if (me == null) return RedirectToAction("Index", "Home");

            var items = _db.Expenses
                .Where(e => e.EmployeeId == me.Id)
                .OrderByDescending(e => e.CreatedAt)
                .ToList();

            ViewBag.PageTitle = "My expenses";
            return View(items);
        }

        // GET: /Expenses/Create
        public IActionResult Create()
        {
            return View(new ExpenseFormViewModel());
        }

        // POST: /Expenses/Create
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ExpenseFormViewModel vm, string submit)
        {
            if (!ModelState.IsValid) return View(vm);

            var me = _user.Current;
            if (me == null) return StatusCode(403);

            var expense = new Expense
            {
                EmployeeId = me.Id,
                ExpenseDate = vm.ExpenseDate,
                Category = vm.Category,
                Amount = vm.Amount,
                Currency = vm.Currency ?? "USD",
                Description = vm.Description,
                ProjectCode = vm.ProjectCode,
                Status = ExpenseStatus.Draft,
                CreatedAt = DateTime.UtcNow
            };

            _db.Expenses.Add(expense);
            await _db.SaveChangesAsync();

            await SaveUploadedReceiptsAsync(expense, vm.Receipts);

            if (string.Equals(submit, "submit", StringComparison.OrdinalIgnoreCase))
            {
                TransitionToSubmitted(expense, me);
                await _db.SaveChangesAsync();
                TempData["Toast"] = $"Expense #{expense.Id} submitted to your manager.";
            }
            else
            {
                TempData["Toast"] = $"Expense #{expense.Id} saved as draft.";
            }

            return RedirectToAction(nameof(Details), new { id = expense.Id });
        }

        // GET: /Expenses/Edit/5
        public IActionResult Edit(int id)
        {
            var me = _user.Current;
            if (me == null) return StatusCode(403);

            var expense = _db.Expenses
                .Include(e => e.Receipts)
                .FirstOrDefault(e => e.Id == id);

            if (expense == null) return NotFound();
            if (expense.EmployeeId != me.Id || expense.Status != ExpenseStatus.Draft)
                return StatusCode(403);

            return View(new ExpenseFormViewModel
            {
                Id = expense.Id,
                ExpenseDate = expense.ExpenseDate,
                Category = expense.Category,
                Amount = expense.Amount,
                Currency = expense.Currency,
                Description = expense.Description,
                ProjectCode = expense.ProjectCode,
                Status = expense.Status,
                ExistingReceipts = expense.Receipts.ToList()
            });
        }

        // POST: /Expenses/Edit/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ExpenseFormViewModel vm, string submit)
        {
            if (id != vm.Id) return BadRequest();
            if (!ModelState.IsValid)
            {
                vm.ExistingReceipts = _db.Receipts.Where(r => r.ExpenseId == id).ToList();
                return View(vm);
            }

            var me = _user.Current;
            if (me == null) return StatusCode(403);

            var expense = await _db.Expenses.Include(e => e.Receipts).FirstOrDefaultAsync(e => e.Id == id);
            if (expense == null) return NotFound();
            if (expense.EmployeeId != me.Id || expense.Status != ExpenseStatus.Draft) return StatusCode(403);

            expense.ExpenseDate = vm.ExpenseDate;
            expense.Category = vm.Category;
            expense.Amount = vm.Amount;
            expense.Currency = vm.Currency ?? "USD";
            expense.Description = vm.Description;
            expense.ProjectCode = vm.ProjectCode;

            await SaveUploadedReceiptsAsync(expense, vm.Receipts);

            if (string.Equals(submit, "submit", StringComparison.OrdinalIgnoreCase))
            {
                TransitionToSubmitted(expense, me);
                TempData["Toast"] = $"Expense #{expense.Id} submitted to your manager.";
            }
            else
            {
                TempData["Toast"] = $"Expense #{expense.Id} saved.";
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = expense.Id });
        }

        // POST: /Expenses/Submit/5  (submit existing draft)
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(int id)
        {
            var me = _user.Current;
            if (me == null) return StatusCode(403);

            var expense = await _db.Expenses.FirstOrDefaultAsync(e => e.Id == id);
            if (expense == null) return NotFound();
            if (expense.EmployeeId != me.Id || expense.Status != ExpenseStatus.Draft) return StatusCode(403);

            TransitionToSubmitted(expense, me);
            await _db.SaveChangesAsync();
            TempData["Toast"] = $"Expense #{expense.Id} submitted to your manager.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: /Expenses/Details/5
        public IActionResult Details(int id)
        {
            var expense = _db.Expenses
                .Include(e => e.Employee)
                .Include(e => e.Receipts)
                .Include(e => e.Actions).ThenInclude(a => a.Reviewer)
                .FirstOrDefault(e => e.Id == id);

            if (expense == null) return NotFound();

            var me = _user.Current;
            if (me == null) return StatusCode(403);

            // Authorization: employee owns it, OR I'm a manager/finance reviewing
            var allowed = expense.EmployeeId == me.Id
                          || me.Role == UserRole.Manager
                          || me.Role == UserRole.Finance;
            if (!allowed) return StatusCode(403);

            return View(expense);
        }

        // POST: /Expenses/Delete/5 (only own drafts)
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var me = _user.Current;
            if (me == null) return StatusCode(403);

            var expense = await _db.Expenses.Include(e => e.Receipts).FirstOrDefaultAsync(e => e.Id == id);
            if (expense == null) return NotFound();
            if (expense.EmployeeId != me.Id || expense.Status != ExpenseStatus.Draft) return StatusCode(403);

            // Remove receipt files from disk
            foreach (var r in expense.Receipts)
            {
                var path = Path.Combine(_env.WebRootPath, "uploads", expense.Id.ToString(), r.StoredFileName);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }

            _db.Expenses.Remove(expense);
            await _db.SaveChangesAsync();
            TempData["Toast"] = $"Draft #{id} deleted.";
            return RedirectToAction(nameof(MyExpenses));
        }

        // GET: /Expenses/Receipt/5  (download a receipt file)
        public IActionResult Receipt(int id)
        {
            var receipt = _db.Receipts.Include(r => r.Expense).FirstOrDefault(r => r.Id == id);
            if (receipt == null) return NotFound();

            var me = _user.Current;
            if (me == null) return StatusCode(403);

            var allowed = receipt.Expense.EmployeeId == me.Id
                          || me.Role == UserRole.Manager
                          || me.Role == UserRole.Finance;
            if (!allowed) return StatusCode(403);

            var path = Path.Combine(_env.WebRootPath, "uploads", receipt.ExpenseId.ToString(), receipt.StoredFileName);
            if (!System.IO.File.Exists(path)) return NotFound();

            var bytes = System.IO.File.ReadAllBytes(path);
            return File(bytes, receipt.ContentType ?? "application/octet-stream", receipt.FileName);
        }

        private void TransitionToSubmitted(Expense expense, User actor)
        {
            expense.Status = ExpenseStatus.Submitted;
            expense.SubmittedAt = DateTime.UtcNow;
            _db.ApprovalActions.Add(new ApprovalAction
            {
                ExpenseId = expense.Id,
                ReviewerId = actor.Id,
                ReviewerRole = actor.Role,
                Action = ApprovalActionType.Submit,
                Comment = null,
                ActedAt = DateTime.UtcNow
            });
        }

        private async Task SaveUploadedReceiptsAsync(Expense expense, System.Collections.Generic.List<IFormFile> files)
        {
            if (files == null || files.Count == 0) return;

            var folder = Path.Combine(_env.WebRootPath, "uploads", expense.Id.ToString());
            Directory.CreateDirectory(folder);

            foreach (var f in files.Where(x => x != null && x.Length > 0))
            {
                var ext = Path.GetExtension(f.FileName);
                var stored = $"{Guid.NewGuid():N}{ext}";
                var path = Path.Combine(folder, stored);
                using (var fs = System.IO.File.Create(path))
                {
                    await f.CopyToAsync(fs);
                }
                _db.Receipts.Add(new Receipt
                {
                    ExpenseId = expense.Id,
                    FileName = Path.GetFileName(f.FileName),
                    StoredFileName = stored,
                    ContentType = f.ContentType,
                    SizeBytes = f.Length,
                    UploadedAt = DateTime.UtcNow
                });
            }
            await _db.SaveChangesAsync();
        }
    }
}
