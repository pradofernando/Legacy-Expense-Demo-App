using System;
using System.IO;
using System.Linq;
using ContosoExpense.Web.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ContosoExpense.Web.Data
{
    public static class DbSeeder
    {
        public static void Seed(ContosoDbContext db, IWebHostEnvironment env)
        {
            var hasUsersTable = true;
            try
            {
                _ = db.Users.Any();
            }
            catch (SqliteException ex)
                when (ex.SqliteErrorCode == 1 && ex.Message.Contains("no such table", StringComparison.OrdinalIgnoreCase))
            {
                hasUsersTable = false;
            }

            if (!hasUsersTable)
            {
                db.Database.Migrate();
            }

            if (db.Users.Any()) return;

            var dave = new User { Name = "Dave Manager", Email = "dave.manager@contoso.com", Role = UserRole.Manager };
            var eve = new User { Name = "Eve Director", Email = "eve.director@contoso.com", Role = UserRole.Manager };
            var frank = new User { Name = "Frank Finance", Email = "frank.finance@contoso.com", Role = UserRole.Finance };

            db.Users.AddRange(dave, eve, frank);
            db.SaveChanges();

            var alice = new User { Name = "Alice Engineer", Email = "alice@contoso.com", Role = UserRole.Employee, ManagerId = dave.Id };
            var bob   = new User { Name = "Bob Sales",      Email = "bob@contoso.com",   Role = UserRole.Employee, ManagerId = dave.Id };
            var carol = new User { Name = "Carol Marketer", Email = "carol@contoso.com", Role = UserRole.Employee, ManagerId = eve.Id };

            db.Users.AddRange(alice, bob, carol);
            db.SaveChanges();

            var now = DateTime.UtcNow;
            var samples = new[]
            {
                new Expense
                {
                    EmployeeId = alice.Id, ExpenseDate = now.AddDays(-1).Date,
                    Category = ExpenseCategory.Office, Amount = 45.20m,
                    Description = "USB-C dock for home office", ProjectCode = "ENG-2024",
                    Status = ExpenseStatus.Draft, CreatedAt = now.AddDays(-1)
                },
                new Expense
                {
                    EmployeeId = alice.Id, ExpenseDate = now.AddDays(-3).Date,
                    Category = ExpenseCategory.Software, Amount = 199.00m,
                    Description = "Annual JetBrains license", ProjectCode = "ENG-2024",
                    Status = ExpenseStatus.Submitted, CreatedAt = now.AddDays(-3),
                    SubmittedAt = now.AddDays(-2)
                },
                new Expense
                {
                    EmployeeId = bob.Id, ExpenseDate = now.AddDays(-5).Date,
                    Category = ExpenseCategory.Travel, Amount = 612.45m,
                    Description = "Flight SEA->JFK customer visit", ProjectCode = "SALES-Q2",
                    Status = ExpenseStatus.Submitted, CreatedAt = now.AddDays(-5),
                    SubmittedAt = now.AddDays(-4)
                },
                new Expense
                {
                    EmployeeId = bob.Id, ExpenseDate = now.AddDays(-10).Date,
                    Category = ExpenseCategory.Meals, Amount = 87.30m,
                    Description = "Client dinner - Acme Corp", ProjectCode = "SALES-Q2",
                    Status = ExpenseStatus.ManagerApproved, CreatedAt = now.AddDays(-10),
                    SubmittedAt = now.AddDays(-9),
                    ManagerComment = "Approved - within client entertainment policy."
                },
                new Expense
                {
                    EmployeeId = carol.Id, ExpenseDate = now.AddDays(-7).Date,
                    Category = ExpenseCategory.Training, Amount = 1499.00m,
                    Description = "MarketingProfs annual conference", ProjectCode = "MKT-2024",
                    Status = ExpenseStatus.ManagerApproved, CreatedAt = now.AddDays(-7),
                    SubmittedAt = now.AddDays(-6),
                    ManagerComment = "Approved. Good ROI for brand work."
                },
                new Expense
                {
                    EmployeeId = alice.Id, ExpenseDate = now.AddDays(-20).Date,
                    Category = ExpenseCategory.Lodging, Amount = 320.75m,
                    Description = "Hotel - DevDays Redmond", ProjectCode = "ENG-2024",
                    Status = ExpenseStatus.FinanceApproved, CreatedAt = now.AddDays(-20),
                    SubmittedAt = now.AddDays(-19), DecidedAt = now.AddDays(-17),
                    ManagerComment = "Approved.",
                    FinanceComment = "Paid via payroll 2024-04."
                },
                new Expense
                {
                    EmployeeId = bob.Id, ExpenseDate = now.AddDays(-30).Date,
                    Category = ExpenseCategory.Mileage, Amount = 64.40m,
                    Description = "Mileage to partner site", ProjectCode = "SALES-Q1",
                    Status = ExpenseStatus.FinanceApproved, CreatedAt = now.AddDays(-30),
                    SubmittedAt = now.AddDays(-29), DecidedAt = now.AddDays(-26),
                    ManagerComment = "OK.",
                    FinanceComment = "Reimbursed."
                },
                new Expense
                {
                    EmployeeId = carol.Id, ExpenseDate = now.AddDays(-12).Date,
                    Category = ExpenseCategory.Other, Amount = 250.00m,
                    Description = "Team trivia night gift cards", ProjectCode = "MKT-2024",
                    Status = ExpenseStatus.ManagerRejected, CreatedAt = now.AddDays(-12),
                    SubmittedAt = now.AddDays(-11), DecidedAt = now.AddDays(-10),
                    ManagerComment = "Not eligible - personal team event."
                },
                new Expense
                {
                    EmployeeId = alice.Id, ExpenseDate = now.AddDays(-25).Date,
                    Category = ExpenseCategory.Office, Amount = 899.00m,
                    Description = "Standing desk", ProjectCode = "ENG-2024",
                    Status = ExpenseStatus.FinanceRejected, CreatedAt = now.AddDays(-25),
                    SubmittedAt = now.AddDays(-24), DecidedAt = now.AddDays(-22),
                    ManagerComment = "Approved.",
                    FinanceComment = "Furniture must go through facilities request, not expense."
                },
                new Expense
                {
                    EmployeeId = bob.Id, ExpenseDate = now.AddDays(-2).Date,
                    Category = ExpenseCategory.Meals, Amount = 42.10m,
                    Description = "Working lunch - prep for QBR", ProjectCode = "SALES-Q2",
                    Status = ExpenseStatus.Submitted, CreatedAt = now.AddDays(-2),
                    SubmittedAt = now.AddDays(-1)
                }
            };
            db.Expenses.AddRange(samples);
            db.SaveChanges();

            foreach (var ex in samples.Where(s => s.Status != ExpenseStatus.Draft))
            {
                db.ApprovalActions.Add(new ApprovalAction
                {
                    ExpenseId = ex.Id, ReviewerId = ex.EmployeeId, ReviewerRole = UserRole.Employee,
                    Action = ApprovalActionType.Submit, Comment = null,
                    ActedAt = ex.SubmittedAt ?? ex.CreatedAt
                });

                if (ex.Status == ExpenseStatus.ManagerApproved
                    || ex.Status == ExpenseStatus.FinanceApproved
                    || ex.Status == ExpenseStatus.FinanceRejected)
                {
                    var mgrId = db.Users.Where(u => u.Id == ex.EmployeeId).Select(u => u.ManagerId).First() ?? dave.Id;
                    db.ApprovalActions.Add(new ApprovalAction
                    {
                        ExpenseId = ex.Id, ReviewerId = mgrId, ReviewerRole = UserRole.Manager,
                        Action = ApprovalActionType.Approve, Comment = ex.ManagerComment,
                        ActedAt = (ex.SubmittedAt ?? ex.CreatedAt).AddDays(1)
                    });
                }

                if (ex.Status == ExpenseStatus.ManagerRejected)
                {
                    var mgrId = db.Users.Where(u => u.Id == ex.EmployeeId).Select(u => u.ManagerId).First() ?? dave.Id;
                    db.ApprovalActions.Add(new ApprovalAction
                    {
                        ExpenseId = ex.Id, ReviewerId = mgrId, ReviewerRole = UserRole.Manager,
                        Action = ApprovalActionType.Reject, Comment = ex.ManagerComment,
                        ActedAt = ex.DecidedAt ?? ex.SubmittedAt ?? ex.CreatedAt
                    });
                }

                if (ex.Status == ExpenseStatus.FinanceApproved)
                {
                    db.ApprovalActions.Add(new ApprovalAction
                    {
                        ExpenseId = ex.Id, ReviewerId = frank.Id, ReviewerRole = UserRole.Finance,
                        Action = ApprovalActionType.Approve, Comment = ex.FinanceComment,
                        ActedAt = ex.DecidedAt ?? ex.SubmittedAt ?? ex.CreatedAt
                    });
                }

                if (ex.Status == ExpenseStatus.FinanceRejected)
                {
                    db.ApprovalActions.Add(new ApprovalAction
                    {
                        ExpenseId = ex.Id, ReviewerId = frank.Id, ReviewerRole = UserRole.Finance,
                        Action = ApprovalActionType.Reject, Comment = ex.FinanceComment,
                        ActedAt = ex.DecidedAt ?? ex.SubmittedAt ?? ex.CreatedAt
                    });
                }
            }
            db.SaveChanges();

            var uploadRoot = Path.Combine(env.WebRootPath ?? "wwwroot", "uploads");
            Directory.CreateDirectory(uploadRoot);
            foreach (var ex in samples.Where(s => s.Status != ExpenseStatus.Draft).Take(5))
            {
                var folder = Path.Combine(uploadRoot, ex.Id.ToString());
                Directory.CreateDirectory(folder);
                var storedName = $"{Guid.NewGuid():N}.txt";
                var filePath = Path.Combine(folder, storedName);
                File.WriteAllText(filePath,
                    $"Sample receipt for expense #{ex.Id}\nMerchant: Contoso Demo Co.\nAmount: {ex.Amount:C}\nDate: {ex.ExpenseDate:d}\n");
                db.Receipts.Add(new Receipt
                {
                    ExpenseId = ex.Id,
                    FileName = $"receipt-{ex.Id}.txt",
                    StoredFileName = storedName,
                    ContentType = "text/plain",
                    SizeBytes = new FileInfo(filePath).Length,
                    UploadedAt = ex.SubmittedAt ?? ex.CreatedAt
                });
            }
            db.SaveChanges();
        }
    }
}
