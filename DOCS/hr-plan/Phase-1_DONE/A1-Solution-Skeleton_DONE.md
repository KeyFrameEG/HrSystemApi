# P1-A1: Solution skeleton

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | - |
| Branch | `Main-Branch` |
| Screens | - |
| Sources | Senior's decision: a new backend project, .NET 10, the same layers as Done |

Read `00-General-Plan.md` first.

## Goal

An empty solution with the four layers of Done exists, builds, and is ready for P1-A2.

## What was done

- **Location:** `D:\KF Projects\Done Project\DoneHR_API\`, a new git repository on `Main-Branch`, remote `https://github.com/mustafa3issa/DoneHR_API` (first push 2026-12-05).
- **Solution:** `DoneHR.sln` (classic `.sln` format, not `.slnx`).
- **Projects** (all `net10.0`, `Nullable` and `ImplicitUsings` enabled by the templates):
  - `DoneHR/API/API.csproj` (ASP.NET Core Web API with controllers, no OpenAPI package, the sample controller removed).
  - `DoneHR/BLL/BLL.csproj`, `DoneHR/DAL/DAL.csproj`, `DoneHR/Helper/Helper.csproj` (class libraries, the sample class removed).
- **References** (as in Done): API -> BLL, Helper; BLL -> DAL, Helper; DAL -> Helper.
- **`.gitignore`** from `dotnet new gitignore`.
- No package, no code, no database yet: they start in P1-A2.

## Checks

- [x] `dotnet build DoneHR.sln`: Build succeeded, 0 warnings, 0 errors (2026-12-05, SDK 10.0.401).
- [x] The four projects are in the solution with the references above.
