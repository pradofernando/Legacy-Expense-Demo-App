# Contoso Expense Reimbursement Portal — Legacy .NET 5 Demo

A deliberately-legacy ASP.NET Core 5.0 MVC web app simulating an internal **Contoso
Expense Reimbursement Portal**. Built as the "before" snapshot for a hands-on
modernization exercise (target: **.NET 8/9**, containerized hosting, modern auth,
managed database, blob receipt storage, etc).

## What it does

A complete employee → manager → finance approval workflow:

| Feature                 | URL                          | Role         |
| ----------------------- | ---------------------------- | ------------ |
| Role-aware dashboard    | `/`                          | Anyone       |
| Submit expense + receipts | `/Expenses/Create`         | Employee     |
| Edit / resubmit draft   | `/Expenses/Edit/{id}`        | Employee     |
| My expenses list        | `/Expenses/MyExpenses`       | Employee     |
| Expense details + timeline | `/Expenses/Details/{id}`  | Owner / Reviewer |
| Manager approval queue  | `/Approvals/Manager`         | Manager      |
| Finance approval queue  | `/Approvals/Finance`         | Finance      |
| Review / Approve / Reject | `/Approvals/Review/{id}`   | Manager / Finance |
| History (approved / rejected / all) | `/History?tab=...` | Anyone |
| Switch active user (dummy auth) | dropdown in nav bar  | Anyone       |

### Workflow state machine

```
Draft ──submit──▶ Submitted ──manager approve──▶ ManagerApproved
                  │                                  │
                  │                                  └─finance approve──▶ FinanceApproved  (= Paid, terminal)
                  │                                  └─finance reject ──▶ FinanceRejected (terminal)
                  └─manager reject──▶ ManagerRejected (terminal)
```

## Tech stack (deliberately legacy)

- **ASP.NET Core 5.0 MVC** (EOL — the whole point)
- **Entity Framework Core 5.0** with **SQLite** (`contoso.db` in the project dir)
- **Razor views** + **Bootstrap 4** (default .NET 5 template) + jQuery
- **Session-based "dummy" auth** (no real Identity / OIDC). Active user lives in
  `HttpContext.Session` and is swapped via a navbar dropdown.
- **Local file system** for receipt uploads (`wwwroot/uploads/{expenseId}/`)
- All wiring lives in **`Startup.cs`** (no minimal hosting yet)
- Synchronous DB seeding on application startup (`DbSeeder.Seed`)

These choices are intentional smells — each one becomes a modernization talking
point later (e.g., move uploads to Blob Storage, swap session auth for Entra ID,
adopt minimal hosting / WebApplicationBuilder, switch to managed SQL / Postgres,
make startup async, etc.).

## Seed data

On first run, `DbSeeder` populates the SQLite DB with:

- **6 users**:
  - Managers — Dave (id 1), Eve (id 2)
  - Finance — Frank (id 3)
  - Employees — Carol (id 4), Bob (id 5), Alice (id 6)
- **10 sample expenses** distributed across every status (Draft, Submitted,
  ManagerApproved, FinanceApproved/Paid, ManagerRejected, FinanceRejected) so the
  dashboard, queues, and History tabs are all populated immediately.
- **5 placeholder receipt files** (small text files) attached to a few expenses.

The seeder is idempotent — it skips if `Users` already has rows.

Default active user (first visit) is the first Employee by Id: **Carol Marketer**.

## Prerequisites

- Windows / macOS / Linux with the **.NET 5.0 SDK** installed
  (this repo targets `5.0.408` via `global.json`)
- A modern browser

If `dotnet --version` doesn't show a 5.x SDK, install one from
<https://dotnet.microsoft.com/en-us/download/dotnet/5.0> (server / "out-of-support"
section). On Windows ARM64 you can use:

```powershell
iwr -UseBasicParsing -OutFile $env:TEMP\dotnet-install.ps1 `
  https://dot.net/v1/dotnet-install.ps1
& $env:TEMP\dotnet-install.ps1 -Channel 5.0 -InstallDir "$env:USERPROFILE\.dotnet"
# Then use the user-local host:
& "$env:USERPROFILE\.dotnet\dotnet.exe" --list-sdks
```

> **Note (Windows):** the global `dotnet` host in `C:\Program Files\dotnet` does
> **not** multi-level-lookup into `%USERPROFILE%\.dotnet`. If you install the
> SDK into your user profile, you must invoke that host explicitly
> (`& "$env:USERPROFILE\.dotnet\dotnet.exe" ...`).

## Run it

```powershell
cd "src\ContosoExpense.Web"
dotnet restore
dotnet run
```

Then browse to **<http://localhost:5000>** (the default profile).

To pin the port (the smoke tests used `5080`):

```powershell
$env:ASPNETCORE_URLS = "http://localhost:5080"
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --no-launch-profile
```

## Demo script (suggested)

1. **Land as Carol (Employee)** — Dashboard shows her drafts, submitted, and YTD
   reimbursed totals. Note "My Expenses" list with mixed statuses.
2. **Submit a new expense** — `New Expense` → fill in form → attach a receipt →
   click **Submit for approval**. It moves to status `Submitted`.
3. **Switch to Dave (Manager)** via the navbar dropdown.
4. **Manager Queue** — see the pending submissions. Click one → **Review** →
   leave a comment → **Approve** (or **Reject**).
5. **Switch to Frank (Finance).**
6. **Finance Queue** — see manager-approved items. Approve one to mark it as
   *Approved & Paid* (terminal state).
7. **History** — flip between Approved / Rejected / All tabs.
8. Open any expense's **Details** page to see the **timeline of actions**
   (submit + manager action + finance action with comments + timestamps).

## Project layout

```
src/ContosoExpense.Web/
├── Controllers/
│   ├── HomeController.cs           # role-aware dashboard
│   ├── ExpensesController.cs       # CRUD + receipt upload/download
│   ├── ApprovalsController.cs      # manager + finance queues, approve/reject
│   ├── HistoryController.cs        # approved / rejected / all
│   └── UserSwitcherController.cs   # dummy auth
├── Data/
│   ├── ContosoDbContext.cs
│   └── DbSeeder.cs
├── Models/
│   ├── Enums.cs                    # UserRole, ExpenseStatus, ExpenseCategory, ApprovalActionType
│   ├── User.cs, Expense.cs, Receipt.cs, ApprovalAction.cs
│   └── ViewModels/ViewModels.cs
├── Services/
│   ├── ICurrentUserService.cs
│   └── CurrentUserService.cs       # session-backed "logged-in" user
├── Views/
│   ├── Shared/_Layout.cshtml       # Contoso branding (navy + gold) + user switcher
│   ├── Shared/_StatusBadge.cshtml  # reusable status badge partial
│   ├── Shared/_UserSwitcher.cshtml # dropdown partial
│   ├── Home/{Index,NoUser}.cshtml
│   ├── Expenses/{Create,Edit,MyExpenses,Details}.cshtml
│   ├── Approvals/{Queue,Review}.cshtml
│   └── History/Index.cshtml
├── wwwroot/
│   ├── css/site.css                # KPI cards, status timeline
│   └── uploads/                    # receipts, created at runtime
├── Program.cs, Startup.cs, appsettings.json
└── ContosoExpense.Web.csproj
```

## Database

- **Engine:** SQLite via `Microsoft.EntityFrameworkCore.Sqlite 5.0.17`
- **Connection string:** `Data Source=contoso.db` (`appsettings.json`)
- **Schema bootstrap:** `db.Database.EnsureCreated()` in `Program.Main` (no
  migrations yet — another modernization candidate)
- To wipe and reseed: stop the app, delete `src\ContosoExpense.Web\contoso.db`
  and the `wwwroot/uploads` folder, then run again.

## Known legacy traits (a.k.a. modernization opportunities)

These are intentional and should *not* be "fixed" — they are the curriculum:

- **.NET 5 is end-of-support** — upgrade path to .NET 8 (LTS) or .NET 9.
- **`Startup.cs` + `Program.Main`** — convert to the minimal hosting model
  (`WebApplication.CreateBuilder`).
- **Session-based dummy auth** — replace with **Entra ID** / OIDC + real
  role-based authorization policies.
- **Receipts on local disk** — move to **Azure Blob Storage** (or S3).
- **SQLite file DB** — migrate to **Azure SQL** / **PostgreSQL Flexible Server**
  with EF Core migrations.
- **Synchronous controller actions / EF calls** in many places — make async.
- **Bootstrap 4 + jQuery** — modernize the UI (Bootstrap 5, or a SPA).
- **Client-side `.AsEnumerable().Sum()` workaround** in `HomeController` for
  decimal aggregates — EF Core 5 + SQLite can't `SUM(decimal)` server-side.
  Newer EF / a server DB fixes this.
- **`return StatusCode(403)`** in controllers because no authentication scheme
  is registered. Real auth lets us go back to `Forbid()` with proper challenges.
- **No tests.** Add unit + integration tests during modernization.
- **No CI/CD.** Add GitHub Actions + container packaging + deploy to
  **Azure App Service** or **Container Apps**.
- **No telemetry.** Add **Application Insights** / OpenTelemetry.
- **No feature flags, no configuration provider beyond appsettings.json.**

## Smoke test (manual)

The repo has been smoke-tested end-to-end via `curl` against `http://localhost:5080`:

- Default user is Carol Marketer (first Employee).
- Switching to Dave shows 3 pending items in `/Approvals/Manager`.
- Approving moves the item into Frank's `/Approvals/Finance` queue.
- Finance approval flips the expense to *Approved & Paid* and the Details
  timeline shows all three actions (submit, manager approve, finance approve).
- A brand-new Alice expense submitted via `POST /Expenses/Create` appears
  immediately in `/Expenses/MyExpenses` with the `Submitted` badge.

All 14 end-to-end checks pass on a fresh DB.
