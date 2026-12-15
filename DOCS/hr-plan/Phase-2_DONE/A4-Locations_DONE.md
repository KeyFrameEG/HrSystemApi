# P2-A4: Locations (branches)

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P2-A1 |
| Branch | `feature/hr-p2` |
| Screens | ش15 |
| Sources | SRS FR-ORG-04, UI/UX section 10; decisions of 2026-12-07; prototype of 2026-12-08 (plan section 2.11) |

Read `00-General-Plan.md` first.

## Goal

Branches exist with their company, country, time zone, and check-in radius.

## Scope

1. **Location (branch):** company (required, active), country (`EG` or `SA`; it decides the rules of the employees who work there: leave, holidays, weekly off days, payroll, bank file), name, city (the short label in the org chart and the companies lists, such as "القاهرة"; decided with the senior 2026-12-15), address, latitude (-90 to 90), longitude (-180 to 180), attendance radius in whole meters (1 or more), time zone (IANA id; the country's when it is not sent), active. All of them are required except the time zone. The coordinates can be typed when the map fails. No network addresses: check-in uses the phone's GPS only (decision 2026-12-06).
2. Every branch has its coordinates and radius, so web check-in always has a point to compare with (P8-A2).
3. The company and the country are chosen when the branch is added and are not editable after that (the history of its employees keeps its rules). A branch added under the wrong company or country is deactivated and added again; a transfer moves employees between branches (P3-A5).
4. **Endpoints** under `Org`: `GetLocations` (filters: company, country, active; each row has the company, the country, and the number of biometric devices, zero until P8-A3, and of employees, zero until Phase 3), `AddLocation`, `EditLocation` (name, city, address, coordinates, radius, time zone), `SetLocationActive`; a company's active branches count in its impact (P2-A1), so it is not deactivated with them. `GetCompanies` (P2-A1) gains each company's active branches and their countries, for the tab "الشركات والفروع" and the companies table of the settings tab "الشركات والدول".

## Checks

- [x] A branch without a name, city, address, latitude, longitude, or radius is refused, and so is a latitude, longitude, or radius out of range: no names is 400 on `nameAr` and `nameEn`; a blank address 400 `errors.address` "This field is required."; no city and no address 400 on both at once, a city over 100 is 400 `errors.city`, and a city is stored trimmed; missing latitude, longitude, and radius 400 on each at once; latitude 90.000001, -90.5, or 7 decimals 400 `errors.latitude` "Enter a latitude from -90 to 90 with at most 6 decimals." (90, -90, and 6 decimals accepted); longitude 180.1, -181, or 7 decimals 400 `errors.longitude` (180 and -180 accepted); radius 0, -5, 10001, or 1.5 is 400 `errors.attendanceRadius` "Enter an attendance radius in whole meters from 1 to 10000." (1 and 10000 accepted). The edit refuses the same.
- [x] The time zone must be a valid id; a branch added without one gets its country's: `Mars/Base`, `Egypt Standard Time` (a Windows name), `africa/cairo` (another case), and 100 letters are 400 `errors.timeZone` "Enter a known IANA time zone, such as Africa/Cairo." (Arabic "أدخل منطقة زمنية معروفة بصيغة IANA، مثل Africa/Cairo."); an Egyptian branch without one or with a blank one stored `Africa/Cairo`, a Saudi one `Asia/Riyadh`; ` Africa/Cairo ` stored trimmed; `Asia/Dubai` kept; an edit without one keeps the branch's own, with one changes it.
- [x] A branch needs an active company and a supported country; an edit leaves both unchanged: company 0 is 400 `errors.companyId` "This field is required.", an inactive or unknown company "Choose an active company."; no country 400 `errors.country` "This field is required.", `US` "The value of this field is not valid."; `sa` stored `SA`; `companyId` and `country` sent to `EditLocation` left the stored ones unchanged (checked in SQL).
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P2A4_Locations` added (`Locations`), `has-pending-model-changes`: "No changes have been made to the model since the last migration."
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: the 4 endpoints are in "Organization" with the branch object, the `branches` of `GetCompanies`, and the `Locations` blocker of the company impact; 11 new keys in both files (231 each), and `CompanyInUse` now names branches; no new permission (`HrOrg.Manage` exists since P1-A4).

Runtime checks: 91 of 91 over two starts on a throwaway database (removed after), covering adding (stored values, the country in any case, the default and chosen time zones), every required field and range above, names (taken in the company, in another case, in Arabic, the same name in another company, one name when the setting allows), editing (fields with the city, company and country unchanged, time zone kept or changed, a taken name, unknown id), the list (fields, order, the company, country, and active filters, names and countries in the request language, a bad filter), activation (the company inactive refuses it, an inactive company's branch is still edited), the company impact with its `Locations` blocker and the 409 in Arabic, `GetCompanies` branches (active only, sorted, with the city, country names in both languages, an empty list), 12 adds of one name at once (one 200 and eleven 409), 401, 403, the HR manager, the phase switch, and the second start. The P2-A3 checks still pass, 82 of 82, P2-A2 97 of 97 and P2-A1 87 of 87 (with the new `CompanyInUse` text), and the phase 1 smoke checks 12 of 12. The API log has no error.

**Prototype check:** ش15 (system admin and HR manager; no other role has the screen) shows per branch الشركة, الدولة, العنوان, خط العرض, خط الطول, نصف قطر الحضور, أجهزة البصمة, and the "نشط" badge: all in `GetLocations` (`companyName`, `countryName`, `address`, `latitude`, `longitude`, `attendanceRadius`, `deviceCount`, `isActive`). Its "تعديل" dialog has الاسم, العنوان, خط العرض (-90 to 90), خط الطول (-180 to 180), نصف قطر الحضور (1 or more), all required, and shows the company and country read only: `EditLocation`, which also takes the city (the dialog needs a city input, as the senior decided). The tab "الشركات والفروع" of ش13 lists الفرع, الشركة, الدولة, قواعد الدولة, أجهزة البصمة, الموظفون: `GetLocations` with `employeeCount`. The org chart's company line ("الفروع: القاهرة (مصر)، الرياض (السعودية)") and the columns "الفروع" ("القاهرة، الرياض") and "الدول" of the settings tab "الشركات والدول": `city` and `countryName` of `branches` in `GetCompanies`. The hire form lists the company's branches as "name · country": `GetLocations?companyId=&isActive=true`. The dashboard's location filter reads the branch names from the same list; check-in (P8-A2) and devices (P8-A3) read the branch from it later.

**Decisions:**
- **Branches have names in both languages** like the other organization records, unique inside the company, and no code (the prototype shows none).
- **A branch has a city**, required, one text up to 100 like the company's headquarters city: the org chart and the settings tab "الشركات والدول" show it as the branch's short label ("القاهرة (مصر)"), apart from the full name. The prototype's edit dialog has no city input, so the senior decided (2026-12-15) to add it to the add and edit form.
- **The time zone is optional**: a new branch without one gets its country's, and an edit without one keeps the branch's own, because the prototype's edit dialog has no time zone field and must not reset a chosen one. Only IANA ids in their own letter case are accepted: Windows names are not portable, and on Windows a lookup in another case succeeds only when the zone is already cached, so accepting it would depend on earlier requests.
- **Coordinates have at most 6 decimals** (about 0.1 meter), and **the radius is 1 to 10000 meters** (like the approved headcount, a bound that stops a typing mistake from making the fence unlimited).
- **A company with active branches is not deactivated** (`Locations` blocker, 409), and a branch is activated only while its company is active, as for sectors and cost centers. A branch has no impact endpoint yet: nothing uses it until employees (Phase 3) and devices (P8-A3), which add their blockers.

**Notes for the next parts:**
- P3-A1: a job record takes only an active branch of its company; count `employeeCount` in `GetLocations` and `GetCompanies`; a branch with employees is not deactivated (an `Employees` blocker and a `GetLocationImpact`).
- P8-A2: check-in reads `Latitude`, `Longitude`, `AttendanceRadius`, and the branch `TimeZone` for the day and the punch times.
- P8-A3: a device belongs to an active branch; count `deviceCount`; a branch with active devices is not deactivated.
