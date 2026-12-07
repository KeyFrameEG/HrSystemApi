# P1-A6: Lookups with system keys

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P1-A2 |
| Branch | `feature/hr-p1` |
| Screens | ش26 (القوائم المرجعية) |
| Sources | SRS 6.3 |

Read `00-General-Plan.md` first.

## Goal

Every reference list the HR screens need exists with system keys, and the configurable ones are managed from settings.

## Scope

1. **Entities** `LookupCategory` and `Lookup` (names in both languages, `SystemKey`, `IsSystem`, `IsActive`, order).
2. **Seeded categories:** `Nationality`, `Gender`, `MaritalStatus`, `Religion`, `Bank`, `DocumentType`, `EducationLevel`, `Relationship`, `AssetType`, `TerminationReason`, `ContractType`, `EmploymentType`, `HrRequestCategory`, with system values such as `DocumentType.Passport`.
3. **Endpoints:** `GET Lookups/GetLookups?category=` (token), `GET Lookups/GetCategories` (the rows of the lookups tab), `POST Lookups/AddLookup`, `POST Lookups/EditLookup`, `POST Lookups/SetActive` (`HrSettings.Manage`). A system value cannot be deactivated or renamed in its key.
4. Code reads lookups by `SystemKey` only.

## Checks

- [x] All categories and system values are seeded once: a fresh database gets the 13 categories and 101 values (40 system values with their keys, 61 starting values without a key; Banks starts empty), log "Seeded 101 lookup value(s)."; after a restart nothing is duplicated, a system value renamed by the admin keeps its name, a starting value the admin deactivated stays inactive, a system value removed by hand comes back at the end of its list, a value made on screen with a system value's name becomes that value (same row), and category names return to the catalog's (log "Seeded 2 lookup value(s).").
- [x] A custom value can be added and deactivated; a system value cannot be deactivated: `AddLookup` returns the id in `outId`, puts the value at the end, and fills `CreatedBy`; a taken Arabic or English name in the same list (any case, after trimming) answers 409, the same name in another list is allowed; Gender, Marital status and Request categories are fixed lists (409 on add). `EditLookup` saves names and order, also on a system value, whose key stays. `SetActive` hides a value from `GetLookups` (shown again with `includeInactive=true`), the same state again changes nothing, a starting value can be deactivated, and a system value answers 409 "A system value cannot be deactivated." / "لا يمكن إيقاف قيمة من قيم النظام." and stays active. Twelve `AddLookup` requests with the same name at the same moment (three rounds): one 200, eleven 409, no 500, one row; two values renamed to one name at once: one holds it, the others 409. Values are never deleted. Without `HrSettings.Manage` (a user with no role): 403 with the standard body on `GetCategories`, `AddLookup`, `EditLookup` and `SetActive`, in both languages; the HR Manager (default grant) and the System Admin can change lookups.
- [x] The read endpoint returns names in the request language: `GetLookups?category=Gender` gives `name` "Male"/"Female" with `Accept-Language: en` and "ذكر"/"أنثى" with `ar`, plus `nameAr` and `nameEn`, for any signed-in user (no token: 401); an unknown category 404, no category 400 `errors.category`. `GetCategories` names the lists in the request language with their value counts.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P1A6_Lookups` added (the two lookup tables, and `EmailIndex` on users made unique), `has-pending-model-changes`: no changes.
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: the 5 `Lookups` endpoints are documented; 7 new keys in both files (78 each); no new permission (`HrSettings.Manage` exists since P1-A4).

Runtime checks: 102 of 102 on a throwaway database over two starts (removed after), the 82 checks of P1-A5 and the 58 of P1-A4 still pass, and `DoneHR_Dev` was upgraded by the start (migration applied, 101 values seeded, `EmailIndex` unique, `GetLookups` and `GetCategories` answer). The logs have no error, token, or password, and no raced name or email: Entity Framework's own entries for a refused save are logged at Debug (`Program.cs`), because the 409 or the error middleware already records the case and the database error would add the refused value; the second start, with those categories at Debug, showed 40 refusals caught.

**Same name at the same moment:** the service checks the name, then saves; two requests can pass the check together. The unique name indexes then refuse the second save, and the service turns that refusal (SQL errors 2601 and 2627, `BLL/Infrastructure/Persistence/DbUpdateErrors.cs`) into the same 409 as the check. The roles screen had the same gap (`AddRole`, `EditRole` answered 500) and now answers 409 "Another role already has this Arabic or English name." the same way: twelve `AddRole` requests with one name at once gave one 200 and eleven 409 (three rounds). The users screen too: the same user name at once answered 500, and the same email was saved twice because Identity's `EmailIndex` was not unique (the login by that email would then fail for both). `EmailIndex` is now unique (users without an email are still allowed), and `AddUser` / `EditUser` turn a refusal of `UserNameIndex` or `EmailIndex` into 409 "This user name is already used." / "This email is already used.": twelve `AddUser` requests with one user name, and twelve with one email, gave one 200 and eleven 409 each (six rounds), one row each; two users edited to one email at once: one holds it, the others 409 (the email, or "The record was changed by someone else." for the same user saved at once).

**What is a system value:** a value a business rule of a later part depends on: Egyptian and Saudi nationality (insurance by nationality), both genders, the four marital statuses, Muslim and Christian (leave eligibility), the identity documents (national ID, passport, residence permit, work permit: encrypted number and identity rules), the family relationships (dependents, bereavement leave), every termination reason (end-of-service formula), fixed-term and indefinite contracts, the three employment types, and the seven request categories (fields and execution per category). Everything else is a starting value the admin may rename or deactivate. Gender, marital status and request categories accept no new values, because code knows all of them.

**Notes for the next parts:**
- Find a value with its key from `Helper.Lookups.LookupKeys` (for example `LookupKeys.DocumentType.Passport`), never by its name or id. An entity that refers to a lookup stores the `Lookup` id; a rule compares the referenced value's `SystemKey`.
- A part that needs a new system value adds its key to `LookupKeys` and the value to `DAL/Seeder/LookupCatalog.cs`: the seeder adds it to existing databases at the next start. A new category goes there too, with its key in `LookupCategoryKeys`.
- P1-A10: the country template fills the `Bank` list with the country's banks.
- P3-A1 and later: accept only an active value when saving a new choice; a record that already holds a deactivated value keeps it and still shows its name.
