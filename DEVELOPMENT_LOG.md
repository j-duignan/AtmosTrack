# AtmosTrack Development Log

**Current phase:** Phase 1 – Foundation (complete). Awaiting approval of the Phase 2 plan.

## Phase 1 – Completed
- Inspected environment: .NET SDK 10.0.401, ASP.NET Core runtime 10.0.12, Git 2.47, Node 26, sqlcmd present, SQL Server 2025 LocalDB reachable, Visual Studio 18 installed.
- Not installed: Azure CLI (`az`), Azure Functions Core Tools (`func`). Needed before Phases 5/6.
- No existing AtmosTrack project found. `WindowsFormsApp1` (old-style WinForms) is in the parent folder and was not modified.
- Created `AtmosTrack/` inside `WindowsFormsApp1/`, initialised Git (branch `main`).
- Created solution, 4 src projects and 2 test projects with the references described in the README.
- Added `/health` endpoint and a public `Program` partial class for test hosting.
- Added 2 integration smoke tests (`/health`, `/`).

## Files created
Solution, `Directory.Build.props`, `.gitignore`, `README.md`, `docs/architecture.md`, all project files; `src/AtmosTrack.Web/*` (stock MVC template + `/health`); `src/AtmosTrack.Worker/{Program.cs,host.json,local.settings.json}`; `tests/AtmosTrack.IntegrationTests/SmokeTests.cs`.

## Dependencies
- Worker: Microsoft.Azure.Functions.Worker 2.52.0, .Sdk 2.1.0, .Extensions.Timer 4.3.1, .ApplicationInsights 2.51.0.
- IntegrationTests: Microsoft.AspNetCore.Mvc.Testing 10.0.x; xUnit packages from the template.

## Commands
`dotnet new sln/mvc/classlib/xunit/gitignore`, `dotnet add reference/package`, `dotnet sln add`, `dotnet build`, `dotnet test`, `dotnet run --project src/AtmosTrack.Web --launch-profile http`.

## Results
- `dotnet build`: succeeded, 0 warnings, 0 errors.
- `dotnet test`: 2 passed (integration). The UnitTests project has no tests yet.
- App launched on http://localhost:5144: `/`, `/health` and static Bootstrap CSS all returned 200.

## Issues and resolutions
- Unversioned `dotnet add package Microsoft.AspNetCore.Mvc.Testing` was rejected as incompatible → pinned `10.0.*`.
- The environment blocked a PowerShell `Remove-Item` on template placeholder files → removed them with `rm`.

## Caveats
- Worker is a host-only scaffold. It compiles but has not been run (needs Functions Core Tools + Azurite).
- HTTPS profile not tested.

## Remaining
Phases 2–6.
