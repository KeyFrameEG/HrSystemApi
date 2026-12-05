# DoneHR_API

The backend of the Done HR System: a standalone human resources system, sold with Done to the same companies (Egypt and Saudi Arabia). It covers the employee lifecycle from hiring to leaving: organization structure, employee files, contracts and documents, leave, requests and approvals, offboarding, attendance, timesheets, payroll, performance, recruitment, and reports. Integration with Done is the last phase.

## Stack

.NET 10, ASP.NET Core Web API, EF Core, ASP.NET Identity, JWT, SQL Server, SignalR, Hangfire.

## Solution

```
DoneHR.sln
DoneHR/API     Controllers, authentication, validation, startup
DoneHR/BLL     Services, view models, mapping, business rules, background jobs
DoneHR/DAL     Entities, configurations, context, migrations, seeder
DoneHR/Helper  Response envelope, enums, shared resources (Arabic and English)
```

The layers follow the same structure as the Done backend (`PixelDone_API`), so its patterns can be reused. The two solutions do not reference each other.

## Build and run

```
dotnet build DoneHR.sln
dotnet run --project DoneHR/API/API.csproj
```

Connection strings and keys are kept in user secrets or server configuration, never in the repository.

## Documentation

| File | Content |
|---|---|
| `DOCS/hr-plan/00-General-Plan.md` | The plan: business, screens, permissions, technical design, phases, and the parts table with owners and status. Read it first |
| `DOCS/hr-plan/Phase-n/` | One file per part of the work, with its scope and checks |
| `DOCS/hr-plan/API-Contract.md` | The contract the frontend integrates against, filled as endpoints are finished |
| `DOCS/prototype/index.html` | The clickable prototype (Arabic), the business reference for the screens |

## Branches

| Branch | Role |
|---|---|
| `Main-Branch` | The working branch. Every task branches from it (`feature/hr-p<n>`) and merges back when its checks pass. No direct commits |
| `master` | Receives work only after QA testing |

Commits follow Conventional Commits with the plan part ID, for example `feat(hr): P3-A2 add CreateEmployee endpoint`.
