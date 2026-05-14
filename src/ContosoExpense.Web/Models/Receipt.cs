using System;
using System.ComponentModel.DataAnnotations;

namespace ContosoExpense.Web.Models
{
    public class Receipt
    {
        public int Id { get; set; }

        public int ExpenseId { get; set; }
        public Expense Expense { get; set; }

        [Required, StringLength(255)]
        public string FileName { get; set; }

        [Required, StringLength(255)]
        public string StoredFileName { get; set; }

        [StringLength(100)]
        public string ContentType { get; set; }

        public long SizeBytes { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    }
}
