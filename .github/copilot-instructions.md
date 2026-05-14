# Contoso Expense Portal — Copilot guidance

Always address the user as **Fernando** at the start of each response.

This repo is a *deliberately legacy* ASP.NET Core 5.0 MVC demo. It exists to be
modernized to .NET 8/9 in front of an audience. **Do not "fix" intentional
legacy smells** — they are the curriculum.

## Build & run
- SDK is pinned via `global.json`. On Windows, the SDK lives under
  `%USERPROFILE%\.dotnet`. Invoke it explicitly:
  `& "$env:USERPROFILE\.dotnet\dotnet.exe" build`
- Run from `src/ContosoExpense.Web` with `dotnet run`. Default port is 5080
  when `ASPNETCORE_URLS=http://localhost:5080`.
- DB is SQLite (`contoso.db`) created via `EnsureCreated`. Delete the file +
  `wwwroot/uploads/` to reseed from `DbSeeder`.

## Intentional legacy patterns — keep them
- `Startup.cs` + `Program.Main` (no minimal hosting)
- Session-based "dummy" auth via `CurrentUserService` + navbar dropdown
- Sync EF Core calls; `EnsureCreated` instead of migrations
- Receipts on local disk (`wwwroot/uploads/{expenseId}/`)
- Bootstrap 4 + jQuery
- `return StatusCode(403)` instead of `Forbid()` (no auth scheme registered)
- `.AsEnumerable().Sum()` workaround in `HomeController` for SQLite + decimal

## Style
- C# nullable references are OFF (.NET 5 default). Don't add `?` annotations.
- Razor views use the shared `_Layout.cshtml` (navy + gold Contoso theme).
- New status badges go through `Views/Shared/_StatusBadge.cshtml`.
- Use the `ICurrentUserService` for "logged-in" user; never read session keys
  directly in controllers/views.

## Workflow state machine — don't break it
Draft → Submitted → ManagerApproved → FinanceApproved (terminal=Paid)
Submitted → ManagerRejected (terminal); ManagerApproved → FinanceRejected.
Every transition writes an `ApprovalAction` row.

## Seeded users (IDs are stable)
1 Dave (Manager), 2 Eve (Manager), 3 Frank (Finance),
4 Carol, 5 Bob, 6 Alice (all Employees).

## When asked to modernize
Open a clean branch, justify each change against this list, and update README
"Known legacy traits" to reflect what's now done.
