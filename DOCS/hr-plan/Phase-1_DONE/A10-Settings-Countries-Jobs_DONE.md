# P1-A10: HR settings, country settings and templates, system currency, phase flags, background jobs

| Item | Value |
|---|---|
| Status | Done (reworked on 2026-12-07) |
| Owner | Mustafa |
| Depends on | P1-A4 |
| Branch | `feature/hr-p1` |
| Screens | ش26 (عام، التنبيهات، الاحتفاظ) |
| Sources | SRS HrSetting, NFR-04, NFR-07; UI/UX sections 16, 29 |

Read `00-General-Plan.md` first.

## Rework of 2026-12-07

The part was built for one company in one country per installation (decision 2026-12-06). The decisions of 2026-12-07 (plan section 2.10) put several companies, with branches in different countries, in one installation, with one currency. The scope and checks below change what was built; the original scope, checks, and decisions after them stay as the record of the first version.

**Scope:**

1. **Country settings and system settings:** each setting in `SettingCatalog` is either system-wide or per country (plan section 2.9). A country setting keeps one history per supported country (`EG`, `SA`); a system setting keeps one. Of the current settings only `General.WeeklyOffDays` is per country; the leave, attendance, and payroll parts add theirs as country settings.
2. **No installation country:** `General.Country` and the `Company:Country` configuration go. A new database seeds both countries: the country settings get the Egyptian and the Saudi starting values, and the `Bank` lookup gets both bank lists, each value with its country (the lookup gets an optional `CountryCode`; `GetLookups` for `Bank` takes an optional `country`).
3. **System currency:** `General.Currency` is one system value, `USD` to start (the prototype's example); HR changes it at setup. Once an amount exists it refuses a change (the first amounts are the grade bands of P2-A3, which add that check).
4. **System starting values:** Hijri display off, the same code pattern, language, alerts, retention, and phase flags as before.
5. **Endpoints:** `GetSettings`, `PreviewChanges`, and `SaveSettings` take `country` for a country setting (required) and refuse it for a system setting; each setting returns its scope (`System` or `Country`). New `GET Settings/GetCountries` (`HrSettings.Manage`): each supported country with the summary of its settings; P2-A1 and P2-A4 add its companies and branches.
6. **Existing databases:** `DoneHR_Dev` was set up for Egypt. The migration keeps its country rows as Egypt's and removes `General.Country`; the start adds the Saudi values and banks that are missing. No customer database exists yet.
7. Update `API-Contract.md`: the "Money" rule (every amount in the system currency; issued records keep their currency code), the `Settings` section, and the `Bank` list.

**Checks:**

- [x] A new database starts with both countries: `General.WeeklyOffDays` has an Egyptian and a Saudi value, both bank lists exist with their country, the currency is `USD`, and nothing needs `Company:Country`: the first start logged "Set up the EG settings and banks.", "Set up the SA settings and banks.", and "Seeded 27 setting(s)." (25 system rows, `General.WeeklyOffDays` for `EG` and `SA`); the Bank list has 12 values with `EG` and 11 with `SA`; `GetSettings` shows `General.Currency` `USD` (scope `System`), Hijri display off, and the weekly off days once per country; `country=sa` keeps the Saudi value only, `country=XX` answers 400 `errors.country`.
- [x] Saving the Saudi value of a country setting leaves the Egyptian value and its history unchanged; a country setting without `country`, or a system setting with it, answers 400 on its row: the preview of "friday, thursday" for `sa` listed one change (`SA`, old "Friday,Saturday", new "Thursday,Friday") and saved nothing; the save added one Saudi row (in the audit log with its country), and the Egyptian value kept its one row and no `changedBy`. One request with the weekly off days and no country, the currency with `EG`, and the weekly off days with `XX` answered 400 on `settings[0].country`, `settings[1].country`, and `settings[2].country`, and saved nothing; one request with both countries and the currency saved three changes.
- [x] `General.Country` no longer exists in the settings, the endpoints, or the code: no row in a new database, no setting object has `isReadOnly`, and no reference to `General.Country`, `Company:Country`, `CompanyOptions`, or `SettingReadOnly` is left outside the migrations.
- [x] `DoneHR_Dev` with its phase 1 data upgrades by the start without losing a row: its weekly off days become Egypt's, and the Saudi values and banks are added: checked first on a restored copy (its weekly off days rows and value kept as `EG`, `General.Country` soft deleted, one setting row added, its banks `EG`, 11 Saudi banks added, its currency kept), then on `DoneHR_Dev` itself ("Applying migration '20261207120244_P1A10_CountrySettings'", "Set up the SA settings and banks.", "Seeded 1 setting(s)."; `GetCountries` answers for both countries).
- [x] The phase 1 checks (plan section 8) still pass, with their counts updated: 76 of 76 (9 migrations, 18 tables, 27 setting rows).
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); one migration for the rework, `P1A10_CountrySettings`; `has-pending-model-changes`: no changes.
- [x] Every new or changed endpoint is in `API-Contract.md`, and every new message is in both `SharedResource` files: the "Money" rule, the `Settings` section (`scope`, `country`, `GetCountries`), and the `Lookups` section (`countryCode`, `country`) are updated; `Country_EG` and `Country_SA` added and `SettingReadOnly` and `Setting_General.Country` removed in both files (145 each).

Runtime checks: 30 of 30 on throwaway databases (a new one over two starts, and a restored copy of `DoneHR_Dev`; all removed after), covering the first start, `GetSettings` with and without a country, preview and save per country, the refused rows, `GetCountries` in both languages with 401 and 403, the banks by country with `AddLookup` and `EditLookup`, the restart (nothing added, no audit row), and the upgrade.

**Decisions of the rework:**
- **System or country, per setting:** of the current settings only the weekly off days are per country; the currency, the code pattern, the language, Hijri display, the alerts, retention, and the phase flags are one value for the installation. Leave, attendance, and payroll parts add their rules as country settings.
- **The currency starts as `USD`** (the prototype's example) and Hijri display starts off; HR changes them at setup. P2-A3 adds the refusal to change the currency once a grade band exists.
- **A country is set up in the run that first gives it country settings**, and its banks join the list then; a restart adds nothing, and a bank HR renamed is never added again.
- **`General.Country` is soft deleted by the migration**, so its history stays; an existing database keeps its country settings and banks as that country's.
- **`GetLookups` with a country returns the values of that country and the values of every country** (`countryCode` null), so a list without countries works the same. `EditLookup` sets the country like the names: an empty `countryCode` makes the value one of every country.
- **`IHrSettings.GetForCountryAsync(key, country)`** reads a country setting; reading a country setting without a country, or a system setting with one, throws, so a mistake shows in development.

## First version (2026-12-06)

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

- [x] Saving a setting records who and when, and the preview lists the changes: `PreviewChanges` returns only real changes (the value is written in its one stored form first, so "egp" is `EGP` and an unchanged value is not a change), with the old value, the new value, and the start day, and saves nothing. `SaveSettings` saves the same changes as new rows (history kept, the audit log has them with the user), and `GetSettings` then shows the value, the start day, `changedBy` (user name), and `changedAt`; saving the same values again answers "There are no changes to save.". A value from tomorrow leaves today's in force and shows as scheduled. The country cannot be changed (409); an unknown key, an out-of-range number, a wrong boolean, option, currency, or code pattern answer 400 on their row; a start day before today 400 `errors.effectiveFrom`. Without `HrSettings.Manage`: 403; without a token: 401.
- [x] Disabling phase 2 makes a phase 2 endpoint answer 404 and removes it from the enabled features: a temporary `[Phase(2)]` endpoint (removed after the check) answered 200, then 404 with the standard body after `Features.Organization` was set to false, and 200 again after it was set back; `GetEnabledFeatures` (any signed-in user) showed Organization off; phase 1 endpoints kept answering.
- [x] A new installation set to Saudi Arabia starts with the Saudi template values; editing a value later changes only that setting: a new database with `Company:Country` = `SA` got the country `SA` (read only), `SAR`, Friday and Saturday off, Hijri dates shown, and the 11 Saudi banks in the Bank list (log "Applied the SA template." and "Seeded 27 setting(s)."). Changing the currency added rows for the changed settings only; the other settings, their history, and the banks stayed. A restart with `Company:Country` = `EG` kept the installation Saudi (one warning in the log, nothing applied again). A new database with `EG` got `EGP`, no Hijri, and the 12 Egyptian banks; an unknown country stops the start with "'Company:Country' must be EG or SA to set up a new installation".
- [x] A test recurring job runs and the dashboard opens only for System Admin: a temporary job (removed after the check) ran on its schedule and Hangfire recorded it as succeeded; a temporary phase 2 job was skipped while phase 2 was off ("Job Zz.Phase2Job skipped: phase 2 is off."). `/hangfire` answers 401 without a token, 403 for a user who is not System Admin, and 200 for the System Admin, whose token is then kept in an HttpOnly cookie limited to `/hangfire` for the dashboard's next pages (a non-admin's cookie: 403). Hangfire keeps its tables in the HR database (schema `HangFire`).
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P1A10_Settings` added (`HrSettings`), `has-pending-model-changes`: no changes.
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: the 4 `Settings` endpoints and the dashboard are documented; 47 new keys in both files (145 each: 4 messages, 13 setting names, 14 phase names, 16 option names); no new permission (`HrSettings.Manage` exists since P1-A4).

Runtime checks: 63 of 63 over three starts on throwaway databases (removed after). The checks of P1-A4 (58), P1-A5 (82), P1-A6 (102, now starting from the template's banks), P1-A7 (91), P1-A8 (51), and P1-A9 (45, with its temporary encrypted fields again) still pass. `DoneHR_Dev` was upgraded by the start: migrations of P1-A8 to P1-A10 applied, the Egyptian template applied (Development sets `Company:Country` = `EG`), 27 settings seeded, and the settings, features, notification settings, and audit endpoints answer. The logs have no error, token, or password.

**Settings (27):**

| Section | Key | Egypt | Saudi Arabia |
|---|---|---|---|
| general | `General.Country` (read only) | `EG` | `SA` |
| general | `General.Currency` | `EGP` | `SAR` |
| general | `General.WeeklyOffDays` | Friday, Saturday | Friday, Saturday |
| general | `General.DefaultLanguage` | `ar` | `ar` |
| general | `General.ShowHijriDates` (display only) | false | true |
| general | `General.EmployeeCodePattern` | `EMP-{0000}` | `EMP-{0000}` |
| general | `Leave.TaskCoverage` (P5-A5) | `WarnOnly` | `WarnOnly` |
| alerts | `Alerts.DocumentExpiryDays`, `Alerts.ContractExpiryDays`, `Alerts.ProbationEndDays` | 30, 30, 14 | 30, 30, 14 |
| alerts | `Alerts.MandatoryNotificationGroups` | AwaitingDecision, EscalationAndDelegation | the same |
| retention | `Retention.YearsAfterLeaving`, `Retention.Action` (P6-A3) | 5, `Archive` | 5, `Archive` |
| features | `Features.{phase}` for phases 2 to 15 | on, Done integration off | the same |

**Decisions:**
- **The country comes from the installation's configuration** (`Company:Country`, `EG` or `SA`): the first start applies its template once and stores the country, which is read only after that. A different configured country later is ignored with a warning. Development sets `EG`, so a fresh checkout needs no setup.
- **Starting values apply from the beginning** (stored with the minimum date), so a calculation for any past day finds them; a change applies from the day chosen (today or later, never earlier).
- **Phase flags are settings** of the section `features`, changed with the same screen and permission. The Done integration (phase 15) starts off until its connection is set up. A recurring job of a phase that is off does not run.
- **Mandatory notification groups are an HR setting** (`Alerts.MandatoryNotificationGroups`, P1-A8 left them in code): the dispatcher and the user's notification settings follow it.
- **Retention defaults to 5 years and archive**, the same in both countries until HR or legal sets otherwise.
- **The Hangfire dashboard** is on in Development and elsewhere only with `Hangfire:DashboardEnabled` = true, for System Admins (pattern of Done). It is opened as `/hangfire?access_token=...`.

**Notes for the next parts:**
- Read a setting with `IHrSettings.GetAsync(SettingKeys.X)` (or `asOf` a day for a calculation); add a new setting to `DAL/Seeder/SettingCatalog.cs` with its Egyptian and Saudi starting values and its name `Setting_{Key}` in both `SharedResource` files: existing installations get it at the next start.
- A controller of phase 2 or later gets `[Phase(n)]` (`API/Filters/PhaseFilter.cs`).
- A recurring job implements `IRecurringJob` (`BLL/Infrastructure/Jobs`) with its id, UTC cron, and phase; the start schedules it and removes schedules of jobs that no longer exist.
- Country starting data (leave policies, holidays, payroll rules, the bank file format) goes to `DAL/Seeder/CountryTemplates.cs` with its part, applied with the template of a new installation; an existing installation gets it through its part's own seeding.
