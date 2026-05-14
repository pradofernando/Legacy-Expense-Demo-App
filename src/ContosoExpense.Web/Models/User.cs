using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ContosoExpense.Web.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string Email { get; set; } = string.Empty;

        public UserRole Role { get; set; }

        public int? ManagerId { get; set; }
        public User? Manager { get; set; }

        public ICollection<User> DirectReports { get; set; } = new List<User>();
        public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
    }
}
