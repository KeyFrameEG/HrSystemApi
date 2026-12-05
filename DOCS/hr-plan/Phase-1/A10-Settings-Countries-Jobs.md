# P1-A10: HR settings, country profiles, phase flags, background jobs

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

HR settings and country profiles exist with their owners and history, disabled phases are hidden, and background jobs can run.

## Scope

1. **Settings** grouped by section (general, alerts, retention, and later sections added by their parts): key, value, effective from, changed by, changed at. Saving returns the summary of changes before confirming (preview + confirm).
2. **General settings:** countries in use, default language, Hijri display (display only), employee code pattern, alert days (documents, contracts, probation), task coverage behaviour placeholder (used in P5-A5), retention period and action (anonymize or archive, used in P6-A3).
3. **Countries and profiles:** `Country` (Egypt, Saudi Arabia seeded) and `CountryProfile` (currency, weekly off days; later parts add payroll rules).
4. **Phase flags:** which phases are enabled; a filter returns 404 for endpoints of a disabled phase, and `GET Settings/GetEnabledFeatures` (token) gives the menu.
5. **Hangfire** with SQL storage and a dashboard protected like Done's `HangfireAuthorizationFilter`; a job registry where parts add their recurring jobs.
6. **Endpoints** (`HrSettings.Manage`): `GET Settings/GetSettings?section=`, `POST Settings/PreviewChanges`, `POST Settings/SaveSettings`, `GET Settings/GetCountryProfiles`, `POST Settings/SaveCountryProfile`.

## Checks

- [ ] Saving a setting records who and when, and the preview lists the changes.
- [ ] Disabling phase 2 makes a phase 2 endpoint answer 404 and removes it from the enabled features.
- [ ] A test recurring job runs and the dashboard opens only for System Admin.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
