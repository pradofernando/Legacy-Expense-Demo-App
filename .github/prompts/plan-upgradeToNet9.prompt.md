# Upgrade Contoso Expense Reimbursement Portal: .NET 5 → .NET 9

You are executing a **narrow runtime upgrade**. Scope is the framework only:
SDK, target framework, EF Core packages, hosting model, and schema-bootstrap
mechanism. Do **not** touch authentication, storage, database engine, UI,
controllers, views, models, services, or the seed data.

After **every** numbered step below: run the verification command, report the
result, then **STOP and wait for the user to say "continue"** before moving on.
Do not chain steps.

---

## Step 1 — Pin the .NET 9 SDK

**Goal:** Make the repo build against the latest .NET 9 SDK.

**Files to touch:**
- [global.json](../../global.json)

**Change:** Set `sdk.version` to the latest installed `9.0.x` SDK and set
`sdk.rollForward` to `"latestFeature"`.

**Verification:**
```powershell
dotnet --info
```
Confirm the resolved SDK is a 9.0.x build.

**STOP — wait for user confirmation before continuing.**

---

## Step 2 — Bump TargetFramework + enable Nullable & ImplicitUsings

**Goal:** Move the project to `net9.0` and turn on the modern C# defaults.

**Files to touch:**
- [src/ContosoExpense.Web/ContosoExpense.Web.csproj](../../src/ContosoExpense.Web/ContosoExpense.Web.csproj)

**Change:** Inside the existing `<PropertyGroup>`, set
`<TargetFramework>net9.0</TargetFramework>` and add
`<Nullable>enable</Nullable>` and `<ImplicitUsings>enable</ImplicitUsings>`.
Do **not** touch package references in this step.

**Verification:**
```powershell
dotnet restore src/ContosoExpense.Web/ContosoExpense.Web.csproj
```
Restore must succeed (build will likely still fail — that's fine for this step).

**STOP — wait for user confirmation before continuing.**

---

## Step 3 — Upgrade EF Core packages to 9.0.x

**Goal:** Align EF Core with the new TFM.

**Files to touch:**
- [src/ContosoExpense.Web/ContosoExpense.Web.csproj](../../src/ContosoExpense.Web/ContosoExpense.Web.csproj)

**Change:** Bump these two `<PackageReference>` versions to the latest stable
`9.0.x`:
- `Microsoft.EntityFrameworkCore.Sqlite`
- `Microsoft.EntityFrameworkCore.Design`

Leave `IncludeAssets` / `PrivateAssets` on `Design` exactly as-is.

**Verification:**
```powershell
dotnet restore src/ContosoExpense.Web/ContosoExpense.Web.csproj
dotnet list src/ContosoExpense.Web/ContosoExpense.Web.csproj package
```
Both EF Core packages must report a 9.0.x resolved version.

**STOP — wait for user confirmation before continuing.**

---

## Step 4 — Clean build

**Goal:** Resolve every compile error and every nullable warning surfaced by
the upgrade **before** touching the hosting model.

**Files to touch:** Whatever the compiler points at — limit edits to the
minimum needed to satisfy nullable analysis (add `?`, use null-forgiving `!`
only where clearly safe, initialize required properties). Do **not** rewrite
logic, do not "improve" code, do not change public signatures unless the
compiler forces it.

**Verification:**
```powershell
dotnet build src/ContosoExpense.Web/ContosoExpense.Web.csproj -warnaserror
```
Build must succeed with zero warnings.

**STOP — wait for user confirmation before continuing.**

---

## Step 5 — Migrate to the minimal hosting model

**Goal:** Replace `Program.Main` + `Startup.cs` with a single
`WebApplication.CreateBuilder` flow, preserving the existing service and
pipeline wiring **exactly**.

**Files to touch:**
- [src/ContosoExpense.Web/Program.cs](../../src/ContosoExpense.Web/Program.cs) — rewrite
- [src/ContosoExpense.Web/Startup.cs](../../src/ContosoExpense.Web/Startup.cs) — **delete only after the build is clean**

**Must be preserved in the new `Program.cs`:**
- Read `ConnectionStrings:Default` with fallback `"Data Source=contoso.db"`.
- `builder.Services.AddDbContext<ContosoDbContext>(opt => opt.UseSqlite(conn))`
- `builder.Services.AddHttpContextAccessor()`
- `builder.Services.AddScoped<ICurrentUserService, CurrentUserService>()`
- `builder.Services.AddDistributedMemoryCache()`
- `builder.Services.AddSession(o => { o.IdleTimeout = TimeSpan.FromHours(2); o.Cookie.HttpOnly = true; o.Cookie.IsEssential = true; })`
- `builder.Services.AddControllersWithViews()`
- Pipeline order: developer exception page in dev / `"/Home/Error"` exception
  handler otherwise → `UseStaticFiles` → `UseRouting` → `UseSession` →
  `UseAuthorization` → `MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}")`.
- The startup `DbSeeder.Seed(db, env)` call inside a service scope, **before**
  `app.Run()`.

**Verification:**
```powershell
dotnet build src/ContosoExpense.Web/ContosoExpense.Web.csproj
```
Build clean. Only after that, delete `Startup.cs` and rebuild — still clean.

**STOP — wait for user confirmation before continuing.**

---

## Step 6 — Switch from `EnsureCreated()` to `Migrate()` + initial migration

**Goal:** Replace the schema-bootstrap call and add the first EF Core
migration so the schema is now version-controlled.

**Files to touch:**
- [src/ContosoExpense.Web/Program.cs](../../src/ContosoExpense.Web/Program.cs) — change `db.Database.EnsureCreated()` to `db.Database.Migrate()` (the existing seeder block currently relies on `EnsureCreated`; locate the call site and swap it).
- New: `src/ContosoExpense.Web/Migrations/*` — generated by the tool.

**Change + verification:**
```powershell
dotnet tool restore
dotnet ef migrations add InitialCreate --project src/ContosoExpense.Web
dotnet build src/ContosoExpense.Web/ContosoExpense.Web.csproj
```
Build must be clean and a `Migrations/` folder must now exist.

> **Heads-up:** if an existing `contoso.db` from a previous `EnsureCreated()`
> run is present, the first `Migrate()` against it may fail because the
> `__EFMigrationsHistory` table is empty. **Do not delete `contoso.db`**
> (see Guardrails). If this occurs, STOP and surface the error to the user.

**STOP — wait for user confirmation before continuing.**

---

## Step 7 — Smoke test on http://localhost:5080

**Goal:** Confirm the upgraded app still works end-to-end.

**Files to touch:** none.

**Run:**
```powershell
$env:ASPNETCORE_URLS = "http://localhost:5080"
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/ContosoExpense.Web --no-launch-profile
```

**Verification (in a second shell, with a cookie jar so the session sticks):**
```powershell
# Default user is Carol (Employee) — landing page
curl.exe -s -o NUL -w "%{http_code}`n" -c cookies.txt -b cookies.txt http://localhost:5080/

# Switch to Dave (Manager, user 1) and hit the manager queue
curl.exe -s -o NUL -w "%{http_code}`n" -c cookies.txt -b cookies.txt -X POST "http://localhost:5080/UserSwitcher/Switch?userId=1"
curl.exe -s -o NUL -w "%{http_code}`n" -c cookies.txt -b cookies.txt http://localhost:5080/Approvals/Manager

# Switch to Frank (Finance, user 3) and hit the finance queue
curl.exe -s -o NUL -w "%{http_code}`n" -c cookies.txt -b cookies.txt -X POST "http://localhost:5080/UserSwitcher/Switch?userId=3"
curl.exe -s -o NUL -w "%{http_code}`n" -c cookies.txt -b cookies.txt http://localhost:5080/Approvals/Finance
```

All three GETs must return `200`.

**Manual:** as Carol, create a new expense via `/Expenses/Create`, attach a
receipt, submit, then download the receipt from the details page. Both must
succeed.

**STOP — report the upgrade complete and wait for user sign-off.**

---

## Guardrails

- **Do not modify [README.md](../../README.md).** It is the source of truth for the demo and is reviewed verbatim.
- **Do not delete [src/ContosoExpense.Web/wwwroot/uploads/](../../src/ContosoExpense.Web/wwwroot/uploads/) or `src/ContosoExpense.Web/contoso.db`.** They contain seeded demo state.
- **Do not "fix" the legacy traits called out in [README.md](../../README.md)** (session-based dummy auth, local-disk receipts, SQLite, sync EF, Bootstrap 4/jQuery, `StatusCode(403)`, client-side decimal aggregation, no tests, no CI, no telemetry, etc.) **unless they directly block this upgrade.** If one blocks the upgrade, STOP and surface it before changing anything.
- **Do not touch the in-progress scratch files** `src/ContosoExpense.Web/Controllers/HomeController.cs.new` and `src/ContosoExpense.Web/Views/Shared/_Layout.cshtml.new`. They are not part of this upgrade.
- **Stop immediately** if any step requires more than ~10 lines of unanticipated code change, surfaces a regression in workflow behavior, or requires altering a public signature in a controller/service. Surface the situation to the user and wait for direction — do not improvise.
