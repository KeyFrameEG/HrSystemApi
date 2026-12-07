# P1-A10: HR settings, company settings and country templates, phase flags, background jobs

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P1-A4 |
| Branch | `feature/hr-p1` |
| Screens | ش26 (عام، التنبيهات، الاحتفاظ) |
| Sources | SRS HrSetting, NFR-04, NFR-07; UI/UX sections 16, 29 |

Read `00-General-Plan.md` first.

## Goal

HR settings and the company settings exist with their owners and history, disabled phases are hidden, and background jobs can run.

## Scope

1. **Settings** grouped by section (general, alerts, retention, and later sections added by their parts): key, value, effective from, changed by, changed at. Saving returns the summary of changes before confirming (preview + confirm).
2. **General settings:** the company's country (set at setup, read only), currency, weekly off days, default language, Hijri display (display only), employee code pattern, alert days (documents, contracts, probation), task coverage behaviour placeholder (used in P5-A5), retention period and action (anonymize or archive, used in P6-A3).
3. **Country templates** (decision 2026-12-06): one installation serves one company in one country, so there are no country tables. Starting values for Egypt and for Saudi Arabia (currency, weekly off days, leave policies, holidays, payroll rules, bank file format, and the country's banks as values of the `Bank` lookup list, which P1-A6 leaves empty; see section 2.9 of the general plan) are seed data. Setup applies the template of the company's country once; after that every value is a company setting edited by HR and finance.
4. **Phase flags:** which phases are enabled; a filter returns 404 for endpoints of a disabled phase, and `GET Settings/GetEnabledFeatures` (token) gives the menu.
5. **Hangfire** with SQL storage and a dashboard protected like Done's `HangfireAuthorizationFilter`; a job registry where parts add their recurring jobs.
6. **Endpoints** (`HrSettings.Manage`): `GET Settings/GetSettings?section=`, `POST Settings/PreviewChanges`, `POST Settings/SaveSettings`.

## Checks

- [ ] Saving a setting records who and when, and the preview lists the changes.
- [ ] Disabling phase 2 makes a phase 2 endpoint answer 404 and removes it from the enabled features.
- [ ] A new installation set to Saudi Arabia starts with the Saudi template values; editing a value later changes only that setting.
- [ ] A test recurring job runs and the dashboard opens only for System Admin.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
