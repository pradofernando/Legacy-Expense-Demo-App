using System;

namespace ContosoExpense.Web.Models
{
    public class ApprovalAction
    {
        public int Id { get; set; }

        public int ExpenseId { get; set; }
        public Expense Expense { get; set; } = null!;

        public int ReviewerId { get; set; }
        public User Reviewer { get; set; } = null!;

        public UserRole ReviewerRole { get; set; }

        public ApprovalActionType Action { get; set; }

        public string? Comment { get; set; }

        public DateTime ActedAt { get; set; } = DateTime.UtcNow;
    }
}
