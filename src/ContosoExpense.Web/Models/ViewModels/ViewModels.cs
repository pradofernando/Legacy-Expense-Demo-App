using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using ContosoExpense.Web.Models;
using Microsoft.AspNetCore.Http;

namespace ContosoExpense.Web.Models.ViewModels
{
    public class ExpenseFormViewModel
    {
        public int Id { get; set; }

        [Required, Display(Name = "Date of expense"), DataType(DataType.Date)]
        public DateTime ExpenseDate { get; set; } = DateTime.Today;

        [Required, Display(Name = "Category")]
        public ExpenseCategory Category { get; set; }

        [Required, Range(0.01, 100000, ErrorMessage = "Amount must be between 0.01 and 100,000.")]
        public decimal Amount { get; set; }

        [Required, StringLength(8)]
        public string Currency { get; set; } = "USD";

        [Required, StringLength(500), Display(Name = "Business purpose")]
        public string Description { get; set; } = string.Empty;

        [StringLength(40), Display(Name = "Project / Cost code")]
        public string? ProjectCode { get; set; }

        [Display(Name = "Attach receipts")]
        public List<IFormFile> Receipts { get; set; } = new List<IFormFile>();

        public List<Receipt> ExistingReceipts { get; set; } = new List<Receipt>();
        public ExpenseStatus Status { get; set; }
    }

    public class DashboardViewModel
    {
        public User Current { get; set; } = null!;
        public int DraftCount { get; set; }
        public int InReviewCount { get; set; }
        public int PendingManagerCount { get; set; }
        public int PendingFinanceCount { get; set; }
        public int ApprovedCount { get; set; }
        public int RejectedCount { get; set; }
        public decimal TotalReimbursedYtd { get; set; }
        public List<Expense> RecentExpenses { get; set; } = new List<Expense>();
        public List<Expense> ActionItems { get; set; } = new List<Expense>();
    }

    public class ApprovalDecisionViewModel
    {
        public int ExpenseId { get; set; }
        public Expense Expense { get; set; } = null!;

        [Required(ErrorMessage = "A comment is required.")]
        [StringLength(500)]
        public string Comment { get; set; } = string.Empty;
    }

    public class HistoryViewModel
    {
        public string Tab { get; set; } = "all";
        public List<Expense> Items { get; set; } = new List<Expense>();
    }
}
