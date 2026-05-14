using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ContosoExpense.Web.Models
{
    public class Expense
    {
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        public User Employee { get; set; } = null!;

        [Required]
        public DateTime ExpenseDate { get; set; }

        public ExpenseCategory Category { get; set; }

        [Range(0.01, 100000)]
        public decimal Amount { get; set; }

        [StringLength(8)]
        public string Currency { get; set; } = "USD";

        [Required, StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [StringLength(40)]
        public string? ProjectCode { get; set; }

        public ExpenseStatus Status { get; set; } = ExpenseStatus.Draft;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? SubmittedAt { get; set; }
        public DateTime? DecidedAt { get; set; }

        public string? ManagerComment { get; set; }
        public string? FinanceComment { get; set; }

        public ICollection<Receipt> Receipts { get; set; } = new List<Receipt>();
        public ICollection<ApprovalAction> Actions { get; set; } = new List<ApprovalAction>();
    }
}
