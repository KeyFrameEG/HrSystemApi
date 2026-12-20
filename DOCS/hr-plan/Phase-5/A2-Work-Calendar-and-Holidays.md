# P5-A2: Work calendar, weekly off days, public holidays

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P5-A1 |
| Step | S1: My HR (section 7) |
| Branch | `feature/hr-s1` |
| Screens | ش30 (العطلات الرسمية) |
| Sources | SRS FR-ATT-02, BR-02; UI/UX section 18 |

Read `00-General-Plan.md` first.

## Goal

Leave days can be counted correctly before the attendance phase exists.

## Scope

1. **Weekly off days** in the country settings (P1-A10), overridable per shift later (P8-A1).
2. **Public holidays** per country: name, from, to, year, country, and an optional branch when a holiday applies to one branch only. A holiday of Egypt never applies to the Riyadh branch, even in the same company.
3. **Working days calculator** in `BLL`: for an employee and a period (the country of their branch on each day), returns each day as working, weekly off, or holiday, with the holiday names. Used by leave, attendance, and payroll.
4. **Endpoints** (`HrHoliday.Manage`): `GET Leave/GetHolidays?year=&country=`, `POST Leave/SaveHoliday`, `POST Leave/DeleteHoliday` (soft).

## Checks

- [ ] A period with a weekend and a holiday returns the right working days with Thursday-Friday and with Friday-Saturday as the weekly off days.
- [ ] A holiday spanning two months is counted in both.
- [ ] A Saudi holiday is not a holiday for an employee of an Egyptian branch.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
