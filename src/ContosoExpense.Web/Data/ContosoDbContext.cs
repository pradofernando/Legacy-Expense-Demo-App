using ContosoExpense.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ContosoExpense.Web.Data
{
    public class ContosoDbContext : DbContext
    {
        public ContosoDbContext(DbContextOptions<ContosoDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<Receipt> Receipts { get; set; }
        public DbSet<ApprovalAction> ApprovalActions { get; set; }

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<User>(e =>
            {
                e.HasIndex(x => x.Email).IsUnique();
                e.HasOne(x => x.Manager)
                 .WithMany(x => x.DirectReports)
                 .HasForeignKey(x => x.ManagerId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            b.Entity<Expense>(e =>
            {
                e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                e.HasOne(x => x.Employee)
                 .WithMany(x => x.Expenses)
                 .HasForeignKey(x => x.EmployeeId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            b.Entity<Receipt>(e =>
            {
                e.HasOne(x => x.Expense)
                 .WithMany(x => x.Receipts)
                 .HasForeignKey(x => x.ExpenseId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            b.Entity<ApprovalAction>(e =>
            {
                e.HasOne(x => x.Expense)
                 .WithMany(x => x.Actions)
                 .HasForeignKey(x => x.ExpenseId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(x => x.Reviewer)
                 .WithMany()
                 .HasForeignKey(x => x.ReviewerId)
                 .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
