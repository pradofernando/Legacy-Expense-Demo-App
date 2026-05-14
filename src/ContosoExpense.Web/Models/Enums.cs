namespace ContosoExpense.Web.Models
{
    public enum UserRole
    {
        Employee = 0,
        Manager = 1,
        Finance = 2
    }

    public enum ExpenseStatus
    {
        Draft = 0,
        Submitted = 1,
        ManagerApproved = 2,
        ManagerRejected = 3,
        FinanceApproved = 4,
        FinanceRejected = 5
    }

    public enum ApprovalActionType
    {
        Submit = 0,
        Approve = 1,
        Reject = 2,
        Resubmit = 3
    }

    public enum ExpenseCategory
    {
        Travel = 0,
        Meals = 1,
        Lodging = 2,
        Office = 3,
        Software = 4,
        Training = 5,
        Mileage = 6,
        Other = 99
    }
}
