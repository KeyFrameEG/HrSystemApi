# P12-A1: Appraisal cycles and templates, probation review

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | Phase 3 |
| Step | S15: Appraisal setup (section 7) |
| Branch | `feature/hr-s15` |
| Screens | ش43 |
| Sources | SRS FR-PRF-01, 05; UI/UX section 24 |

Read `00-General-Plan.md` first.

## Goal

HR sets up appraisal cycles and templates, and probation reviews start by themselves.

## Scope

1. **Template:** sections (objective results, competencies, individual goals), criteria, weights (must total 100%), rating scale (for example 1 to 5 with labels), source per section (manual, or task metrics from Done after integration).
2. **Cycle:** name, type (annual, semi-annual, probation), measured period, self and manager due dates, included employees (all active or chosen departments), template.
3. **Probation review:** a job starts a probation appraisal N days before the probation end (setting).
4. The final score formula is a setting waiting for approval.
5. **Endpoints** (`HrAppraisal.Manage`): `GET Appraisals/GetTemplates`, `POST Appraisals/SaveTemplate`, `GET Appraisals/GetCycles`, `POST Appraisals/SaveCycle`, `POST Appraisals/LaunchCycle`.

## Checks

- [ ] Weights not totalling 100% are refused.
- [ ] Launching a cycle creates one appraisal per included employee and notifies them.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
