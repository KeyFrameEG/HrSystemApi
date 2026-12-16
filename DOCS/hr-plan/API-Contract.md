# HR System: API Contract

This is the reference the frontend developer integrates against. Every endpoint is written here when its part is finished, in the format below. The endpoint groups with their permissions are in `00-General-Plan.md` section 6, and each part file lists its exact endpoints.

## General rules

- Every URL is under `api/{Controller}/{Action}`, and every one needs a token except `Auth/Login`, `Auth/RefreshToken`, `Auth/ForgotPassword`, `Auth/ResetPassword`, and `Files/Open` (which needs a signed URL instead).
- The response is always `RequestResponse`: `isDone`, `message`, `data`, `outId`, `totalCount`, `statusCode` (0 on success), and `errors` on invalid input only.
- The language of messages follows the `Accept-Language` header (`ar-EG` or `en-US`).
- Paging on lists: `pageNumber`, `pageSize`, `sortBy`, `sortType`.
- **403:** the user does not have the action's permission. The body is always the same, whether a policy or a rule inside the endpoint refused.
- **404 / NotFound:** the record does not exist, or is outside the user's scope. Both get the same response on purpose.
- **Phases switched off:** every endpoint of a phase the installation switched off answers 404, as if it did not exist. Build the menu from `Settings/GetEnabledFeatures`.
- **401:** no token, an expired token, or the session was ended after the user's roles or permissions changed.
- **Sensitive fields** (`00-General-Plan.md` section 4.5) are left out of the response for users without the permission. The frontend shows the field only when it is present.
- **Files** are returned as names; the signed URL for display comes from `POST Files/SignUrls`.
- **Money** is in the system currency (`General.Currency`, one for all companies), so totals add up across companies and countries. A record that is issued (payslip, bank file, journal) also returns the currency code it was issued with.
- **Dates** are `yyyy-MM-dd`; attendance times are returned with their time zone offset.

## Refused requests

Every refusal returns the same envelope with `isDone: false` and a localized `message`. `statusCode` says which case it is:

| HTTP | `statusCode` | Case | Extra |
|---|---|---|---|
| 400 | 3 | Invalid input (validation, or a body that cannot be read) | `errors`: an object with one entry per field (camelCase), each an array of messages |
| 401 | 5 | Not signed in: no token, an expired or ended session, or a refused login | `message` says why on the `Auth` endpoints; "Please log in to continue." elsewhere |
| 403 | 6 | Signed in, but without the permission the action needs | Always the same body: "You do not have permission to perform this action." / "ليس لديك صلاحية لتنفيذ هذا الإجراء." |
| 404 | 2 | The record does not exist or is outside the user's scope | - |
| 409 | 4 | A business rule refused the action | `message` names the rule; `data` carries details when the endpoint says so (for example what blocks a deactivation), otherwise `null` |
| 500 | 1 | Unexpected error | General message only; the detail is in the server log |

`errors` is left out of the response when there are none. A value of the wrong type (in the body or the query) gives the field "The value of this field is not valid." / "قيمة هذا الحقل غير صحيحة."; nested fields are named with dots (`address.floor`). A missing or unreadable body gives the key `body`. Example of a 400 from a validation rule:

```json
{ "isDone": false, "message": "The submitted data is not valid.", "data": null, "outId": 0, "totalCount": null, "statusCode": 3,
  "errors": { "fullName": ["'Full Name' must not be empty."] } }
```

`Accept-Language`: any `en` value (`en`, `en-US`, `en-GB`) gives English and any `ar` value gives Arabic, in the header's order; with no header or another language the answer is Arabic.

## Endpoint format

```
### <Name>
- Verb / Route:
- Permission:
- Request: (fields, type, required or not)
- Response data: (fields)
- Errors:
- Status: Planned / Ready on <branch> / Released
```

## Endpoints

(Added here with each part.)

## Auth

**Tokens.** Send the access token as `Authorization: Bearer <accessToken>`. It lasts 30 minutes; before it ends (or on a 401 from another endpoint), call `RefreshToken` once, then retry. The refresh token lasts 7 days from the last refresh and changes on every refresh: always keep the newest one. Send one refresh at a time (share it between browser tabs): a refresh token that was already used, sent again, ends the session and the user must log in. When `RefreshToken` answers 401, go to the login page. The session also ends, with 401 on the next request, when the user's roles or permissions change, the user is deactivated, or the password changes or is reset.

The access token is a JWT with these claims: `sub` (user id), `role` (one per role), `perm` (one per permission), `sid` (session id), `ss` (internal). Times in responses are UTC.

`AuthResult` (the `data` of `Login`, `RefreshToken`, and `ChangePassword`):

```json
{ "accessToken": "...", "accessTokenExpiresAt": "2026-12-06T15:00:00Z",
  "refreshToken": "...", "refreshTokenExpiresAt": "2026-12-13T14:30:00Z",
  "user": { "id": "3f2a...-...", "userName": "admin", "email": "admin@...", "nameAr": "مسؤول النظام", "nameEn": "System Admin",
            "preferredLanguage": "ar", "employeeId": null, "roles": ["SystemAdmin"],
            "permissions": ["HrUsers.Manage", "HrRoles.Manage", "HrSettings.Manage", "HrAudit.View", "..."] } }
```

`user.roles` holds internal role names: the `systemKey` of a system role, the id of a role made on screen; do not show them. `user.permissions` holds every permission key the user has (a System Admin has all of them): show pages and buttons by it.

### Login
- Verb / Route: `POST api/Auth/Login`
- Permission: none (no token)
- Request: `login` (string, required: user name or email), `password` (string, required)
- Response data: `AuthResult`; `message` "Logged in successfully." / "تم تسجيل الدخول بنجاح."
- Errors: 400 with `errors.login` / `errors.password` "This field is required." when empty. 401 with one of: "The user name or password is incorrect." (unknown user and wrong password get the same message on purpose), "This account is deactivated. Contact the system administrator.", "This account is locked after repeated failed attempts. Try again later." (5 wrong passwords lock the account for 15 minutes)
- Status: Ready on `feature/hr-p1`

### RefreshToken
- Verb / Route: `POST api/Auth/RefreshToken`
- Permission: none (no token)
- Request: `refreshToken` (string, required)
- Response data: `AuthResult` with a new access token and a new refresh token; `message` "The session was renewed." / "تم تجديد الجلسة."
- Errors: 400 when empty. 401 "Your session has ended. Please log in again." when the token is unknown, expired, already used, logged out, or ended by a change of access
- Status: Ready on `feature/hr-p1`

### Logout
- Verb / Route: `POST api/Auth/Logout`
- Permission: token
- Request: no body
- Response data: `null`; `message` "Logged out successfully." / "تم تسجيل الخروج بنجاح." Ends this session only: its access token and refresh token stop working; other devices stay signed in
- Errors: 401 without a valid token
- Status: Ready on `feature/hr-p1`

### ChangePassword
- Verb / Route: `POST api/Auth/ChangePassword`
- Permission: token
- Request: `currentPassword` (string, required), `newPassword` (string, required)
- Response data: `AuthResult` for this device (replace the stored tokens); every other session of the user ends. `message` "The password was changed. Other devices were logged out."
- Errors: 400 with `errors.currentPassword` "The password is incorrect.", or `errors.newPassword` with one message per broken rule (at least 8 characters, a digit, a lower-case and an upper-case letter, a symbol). 401 without a valid token
- Status: Ready on `feature/hr-p1`

### ForgotPassword
- Verb / Route: `POST api/Auth/ForgotPassword`
- Permission: none (no token)
- Request: `email` (string, required, email format)
- Response data: `null`; always the same `message` "If the email is registered, a link to reset the password has been sent to it.", whether the email exists or not. The email holds a link to the frontend page `<ResetPasswordUrl>?email=...&token=...`, valid for 30 minutes (until the SMTP settings exist, no email is actually sent)
- Errors: 400 when the email is empty or not an email
- Status: Ready on `feature/hr-p1`

### ResetPassword
- Verb / Route: `POST api/Auth/ResetPassword`
- Permission: none (no token)
- Request: `email` (string, required), `token` (string, required: both as they came in the link), `newPassword` (string, required)
- Response data: `null`; `message` "The password was reset. Please log in with the new password." Every session of the user ends and a lockout is cleared
- Errors: 400 with `errors.token` "The reset link is invalid or has expired." (also for a link already used), or `errors.newPassword` with the password rules
- Status: Ready on `feature/hr-p1`

## Roles

Every `Roles` endpoint needs the `HrRoles.Manage` permission (403 without it). The user's permissions are the `permissions` of the login answer (`AuthResult.user.permissions`) and the `perm` claims of the token: show a page or a button only when its permission is there. A change of a role's permissions ends the sessions of the role's users (401 on their next request, then a new login).

### GetRoles
- Verb / Route: `GET api/Roles/GetRoles`
- Permission: `HrRoles.Manage`
- Request: -
- Response data: array of roles, system roles first: `id` (string), `nameAr`, `nameEn`, `isSystem` (bool: cannot be deleted), `systemKey` (`SystemAdmin`, `HrManager`, `HrSpecialist`, `PayrollOfficer`, `FinanceApprover`, `Employee`, or `null` for a role made on screen), `usersCount` (int), `permissions` (array of permission keys). `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 401, 403
- Status: Ready on `feature/hr-p1`

```json
{ "id": "7b1e...", "nameAr": "مسؤول الرواتب", "nameEn": "Payroll Officer", "isSystem": true, "systemKey": "PayrollOfficer",
  "usersCount": 0, "permissions": ["HrEmployee.List", "HrPayroll.View", "..."] }
```

The `SystemAdmin` role always has every permission and its list cannot be changed: show it read only ("all permissions").

### GetPermissions
- Verb / Route: `GET api/Roles/GetPermissions`
- Permission: `HrRoles.Manage`
- Request: -
- Response data: array of groups in screen order: `key`, `nameAr`, `nameEn`, `permissions` (array of `key`, `nameAr`, `nameEn`). 14 groups and 54 permissions today; show the name in the user's language and send the `key`
- Errors: 401, 403
- Status: Ready on `feature/hr-p1`

```json
{ "key": "Administration", "nameAr": "الإدارة والصلاحيات", "nameEn": "Administration",
  "permissions": [ { "key": "HrUsers.Manage", "nameAr": "إدارة المستخدمين", "nameEn": "Manage users" } ] }
```

### AddRole
- Verb / Route: `POST api/Roles/AddRole`
- Permission: `HrRoles.Manage`
- Request: `nameAr` (string, required, up to 200), `nameEn` (string, required, up to 200), `permissions` (array of permission keys, optional: the new role gets only these; empty or missing gives none)
- Response data: the new role's `id` (string); `message` "The role was added successfully." / "تمت إضافة الدور بنجاح."
- Errors: 400 `errors.nameAr` / `errors.nameEn` "This field is required." (or "The value of this field is not valid." when longer than 200); 400 `errors.permissions` "One or more permissions are not known." for a key that does not exist (`errors.permissions[0]` for an empty key); 409 "Another role already has this Arabic or English name."
- Status: Ready on `feature/hr-p1`

### EditRole
- Verb / Route: `POST api/Roles/EditRole`
- Permission: `HrRoles.Manage`
- Request: `id` (string, required), `nameAr` (string, required, up to 200), `nameEn` (string, required, up to 200). System roles can be renamed too; their `systemKey` does not change
- Response data: `null`; `message` "The role was updated successfully." / "تم تعديل الدور بنجاح."
- Errors: 400 as in `AddRole`; 404 when the role does not exist; 409 "Another role already has this Arabic or English name."; 409 "The record was changed by someone else. Reload it and try again." when someone saved the role at the same moment
- Status: Ready on `feature/hr-p1`

### SetRolePermissions
- Verb / Route: `POST api/Roles/SetRolePermissions`
- Permission: `HrRoles.Manage`
- Request: `roleId` (string, required), `permissions` (array of permission keys: the full list after the change; an empty array removes all)
- Response data: `null`; `message` "The role's permissions were saved. The users of this role need to log in again." The users of the role are signed out (401 on their next request); sending the same list again changes nothing and signs nobody out
- Errors: 400 `errors.permissions` for an unknown key; 404 when the role does not exist; 409 "The System Admin role always has every permission; its permissions cannot be changed."; 409 "You cannot remove your own permission to manage users." when the role loses `HrUsers.Manage` and it is the only one of the signed-in user's roles that gives it; 409 on a save at the same moment (as in `EditRole`)
- Status: Ready on `feature/hr-p1`

### DeleteRole
- Verb / Route: `POST api/Roles/DeleteRole`
- Permission: `HrRoles.Manage`
- Request: `id` (string, required)
- Response data: `null`; `message` "The role was deleted successfully." / "تم حذف الدور بنجاح."
- Errors: 400 `errors.id` when empty; 404 when the role does not exist; 409 "A system role cannot be deleted."; 409 "A role assigned to users cannot be deleted. Remove it from the users first." (use `usersCount` to disable the button); 409 "Positions suggest this role. Change their suggested role first." / "وظائف تقترح هذا الدور. غيّر الدور المقترح لها أولًا." (see `Org/GetPositions`)
- Status: Ready on `feature/hr-p1`

### GetFieldAccessMatrix
- Verb / Route: `GET api/Roles/GetFieldAccessMatrix`
- Permission: `HrRoles.Manage`
- Request: -
- Response data: the rows of the read-only "who sees what" tab (plan section 4.5), in the request language: `key` (`Job`, `Identity`, `Bank`, `Salary`, `CostRate`, `Medical`, `InterviewFeedback`, `ExitInterview`), `name`, `whoSees` (text), `permissions` (the keys that open this field group), `viewIsLogged` (bool: each view is recorded)
- Errors: 401, 403
- Status: Ready on `feature/hr-p1`

```json
{ "key": "Identity", "name": "Identity and passport numbers",
  "whoSees": "The employee, and holders of View identity, passport, and bank data. Every view is logged.",
  "permissions": ["HrEmployee.ViewSensitive"], "viewIsLogged": true }
```

## Users

Every `Users` endpoint needs the `HrUsers.Manage` permission (403 without it). Users are never deleted, only deactivated. Rules for everyone, System Admin included: nobody deactivates themself or takes `HrUsers.Manage` away from themself, and the system always keeps one active System Admin. Only a System Admin gives or takes the `SystemAdmin` role or changes a user who holds it: anyone else gets 403 (use the `systemKey` of `roles` to disable those buttons).

The user object (`UserVM`), in `GetUsers` and `GetUserById`: `id` (string), `userName`, `email`, `nameAr`, `nameEn`, `preferredLanguage` (`ar` / `en`), `isActive`, `isLockedOut` (too many wrong passwords; ends by itself or with a password reset), `createdAt` (UTC, without an offset), `employeeId` (int or `null`: no employee file, an HR-only user), `employeeCode` (the code of the linked file, or `null`), `doneLink` (`null` until the Done integration: show "after integration"), `roles` (array of `id`, `nameAr`, `nameEn`, `systemKey`, system roles first).

```json
{ "id": "3f2a...", "userName": "sara.hr", "email": "sara@company.com", "nameAr": "سارة", "nameEn": "Sara",
  "preferredLanguage": "ar", "isActive": true, "isLockedOut": false, "createdAt": "2026-12-07T09:12:44.513",
  "employeeId": null, "employeeCode": null, "doneLink": null,
  "roles": [ { "id": "7b1e...", "nameAr": "أخصائي الموارد البشرية", "nameEn": "HR Specialist", "systemKey": "HrSpecialist" } ] }
```

### GetUsers
- Verb / Route: `POST api/Users/GetUsers`
- Permission: `HrUsers.Manage`
- Request: all optional: `search` (part of the user name or email, or of the Arabic or English name; names are matched without the differences of Arabic spelling: "احمد" finds "أحمد", "مني" finds "منى", "فاطمه" finds "فاطمة", and the other way round, and without diacritics or letter case), `roleId`, `isActive` (bool), `hasEmployee` (bool: linked to an employee file or not), `pageNumber` (from 1, default 1), `pageSize` (1 to 100, default 10), `sortBy` (`userName`, `email`, `nameAr`, `nameEn`, `createdAt`; default newest first), `sortType` (`asc` / `desc`)
- Response data: array of `UserVM`; `totalCount` is the count of all matches (for the pager)
- Errors: 400 `errors.pageNumber` / `errors.pageSize` / `errors.sortType` / `errors.sortBy` "The value of this field is not valid."
- Status: Ready on `feature/hr-p3`

### GetUserById
- Verb / Route: `GET api/Users/GetUserById?id={id}`
- Permission: `HrUsers.Manage`
- Request: `id` (string, query)
- Response data: `UserVM`
- Errors: 404 when the user does not exist
- Status: Ready on `feature/hr-p1`

### AddUser
- Verb / Route: `POST api/Users/AddUser`
- Permission: `HrUsers.Manage`
- Request: `userName` (string, required, up to 100: English letters, digits, `-` `.` `_`; it is the login and cannot change later), `email` (string, required, up to 256, unique: the user can log in with it too), `nameAr`, `nameEn` (string, required, up to 200), `password` (string, required: at least 8 characters with upper case, lower case, a digit, and a symbol; the admin gives it to the user, who changes it after logging in), `preferredLanguage` (`ar` or `en`, default `ar`), `roleIds` (array of role ids, optional: empty gives none)
- Response data: the new user's `id` (string); `message` "The user was added successfully." / "تمت إضافة المستخدم بنجاح."
- Errors: 400 per field "This field is required."; 400 `errors.userName` "The user name may contain only English letters, digits, and the characters - . _"; 400 `errors.email` "The email is not valid."; 400 `errors.password` with each password rule not met; 400 `errors.preferredLanguage`; 400 `errors.roleIds` "One or more roles are not known." (`errors.roleIds[0]` for an empty id); 403 when `roleIds` has the System Admin role and the caller is not a System Admin; 409 "This user name is already used."; 409 "This email is already used."
- Status: Ready on `feature/hr-p1`

### EditUser
- Verb / Route: `POST api/Users/EditUser`
- Permission: `HrUsers.Manage`
- Request: `id` (string, required), `email`, `nameAr`, `nameEn`, `preferredLanguage` (as in `AddUser`). The user name and the password are not changed here; the user changes the password from `Auth/ChangePassword` or `Auth/ForgotPassword`
- Response data: `null`; `message` "The user was updated successfully." / "تم تعديل المستخدم بنجاح." The user stays signed in
- Errors: 400 as in `AddUser`; 403 when the user is a System Admin and the caller is not; 404; 409 "This email is already used."; 409 "The record was changed by someone else. Reload it and try again."
- Status: Ready on `feature/hr-p1`

### SetActive
- Verb / Route: `POST api/Users/SetActive`
- Permission: `HrUsers.Manage`
- Request: `id` (string, required), `isActive` (bool)
- Response data: `null`; `message` "The user was deactivated and signed out." / "تم إيقاف المستخدم وتسجيل خروجه." or "The user was activated and can log in." / "تم تفعيل المستخدم ويمكنه تسجيل الدخول." A deactivated user is signed out at once (401 on the next request) and the login answers "This account is deactivated. Contact the system administrator." Sending the current state changes nothing
- Errors: 400 `errors.id`; 403 when the user is a System Admin and the caller is not; 404; 409 "You cannot deactivate your own account."; 409 "The system must keep at least one active System Admin."
- Status: Ready on `feature/hr-p1`

### SetRoles
- Verb / Route: `POST api/Users/SetRoles`
- Permission: `HrUsers.Manage`
- Request: `userId` (string, required), `roleIds` (array: the full list after the change; empty removes all)
- Response data: `null`; `message` "The user's roles were saved. The user needs to log in again." / "تم حفظ أدوار المستخدم. يحتاج المستخدم إلى تسجيل الدخول مرة أخرى." The user is signed out (401 on the next request; that includes the caller when they change their own roles). The same list again changes nothing and signs nobody out
- Errors: 400 `errors.roleIds` "One or more roles are not known."; 403 when the change gives or takes the System Admin role, or the user is a System Admin, and the caller is not a System Admin; 404; 409 "You cannot remove your own permission to manage users."; 409 "The system must keep at least one active System Admin."; 409 on a save at the same moment
- Status: Ready on `feature/hr-p1`

### LinkEmployee
- Verb / Route: `POST api/Users/LinkEmployee`
- Permission: `HrUsers.Manage`
- Request: `userId` (string, required), `employeeId` (int, required, above 0)
- Response data: `null`; `message` "The user was linked to the employee file." / "تم ربط المستخدم بملف الموظف."
- Errors: 400 `errors.employeeId`; 403 when the user is a System Admin and the caller is not; 404 when the user or the employee does not exist; 409 "This user is already linked to another employee file." / "هذا المستخدم مرتبط بملف موظف آخر."; 409 "This employee file is already linked to another user." / "ملف الموظف هذا مرتبط بمستخدم آخر." (one file per account and one account per file, BR-01). Linking the same pair again changes nothing and succeeds
- Status: Ready on `feature/hr-p3`

## Lookups

Reference lists for the dropdowns of every screen, and the lookups tab of the HR settings (ش26). Every list has a key (`category`), and every value has an `id`. A **system value** has a `systemKey` such as `DocumentType.Passport`: the system's rules depend on it, so it cannot be deactivated and its key never changes (its names and order can). Other values have `systemKey: null`: values the list started with, or values HR added. Values are never deleted, only deactivated: a deactivated value leaves the dropdowns, and records that already hold it still show its name. Save the value's `id` in other records, never its name.

Lists (`category`): `Nationality`, `Gender`, `MaritalStatus`, `Religion`, `Bank` (each value with its country: 12 Egyptian and 11 Saudi banks to start), `DocumentType`, `EducationLevel`, `Relationship`, `AssetType`, `TerminationReason`, `ContractType`, `EmploymentType`, `HrRequestCategory`. `Gender`, `MaritalStatus` and `HrRequestCategory` are fixed: no value can be added to them (`allowsCustomValues: false`, hide the add button).

The value object (`LookupVM`): `id` (int), `systemKey` (string or `null`), `name` (in the request language: use it in dropdowns), `nameAr`, `nameEn` (for the edit form), `isSystem` (bool: disable the deactivate button), `isActive`, `sortOrder` (int, from 1), `countryCode` (`EG`, `SA`, or `null` for a value of every country; set on banks). Values come sorted by `sortOrder`.

```json
{ "id": 52, "systemKey": "DocumentType.Passport", "name": "Passport", "nameAr": "جواز السفر", "nameEn": "Passport",
  "isSystem": true, "isActive": true, "sortOrder": 2, "countryCode": null }
```

### GetLookups
- Verb / Route: `GET api/Lookups/GetLookups?category={category}&includeInactive={bool}&country={country}`
- Permission: token only (any signed-in user)
- Request: `category` (string, query, required: one of the lists above), `includeInactive` (bool, query, optional, default `false`: `true` for the settings tab), `country` (query, optional, `EG` or `SA` in any letter case: the values of that country and the values of every country; for the bank of an employee, pass the country of their branch)
- Response data: array of `LookupVM`; `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.category` "This field is required."; 400 `errors.includeInactive` for a value that is not `true` or `false`; 400 `errors.country` "The value of this field is not valid." for another country; 401; 404 when the list does not exist
- Status: Ready on `feature/hr-p1`

### GetCategories
- Verb / Route: `GET api/Lookups/GetCategories`
- Permission: `HrSettings.Manage`
- Request: -
- Response data: array of the lists in screen order: `key` (the `category` of the other endpoints), `name` (request language), `nameAr`, `nameEn`, `allowsCustomValues` (bool), `valuesCount` (all values), `activeValuesCount`
- Errors: 401, 403
- Status: Ready on `feature/hr-p1`

```json
{ "key": "Nationality", "name": "الجنسية", "nameAr": "الجنسية", "nameEn": "Nationality", "allowsCustomValues": true,
  "valuesCount": 42, "activeValuesCount": 42 }
```

### AddLookup
- Verb / Route: `POST api/Lookups/AddLookup`
- Permission: `HrSettings.Manage`
- Request: `category` (string, required), `nameAr`, `nameEn` (string, required, up to 200, unique in the list), `countryCode` (optional, `EG` or `SA`: a value of one country, such as a bank; empty for every country). The value is added active, at the end of the list
- Response data: `null`; the new value's id in `outId`; `message` "The value was added successfully." / "تمت إضافة القيمة بنجاح."
- Errors: 400 per field "This field is required."; 400 "The value of this field is not valid." for a name over 200 characters or another country in `countryCode`; 403; 404 when the list does not exist; 409 "This list has fixed values; new values cannot be added to it." / "قيم هذه القائمة ثابتة ولا يمكن إضافة قيم جديدة إليها."; 409 "Another value in this list already has this Arabic or English name." / "توجد قيمة أخرى في هذه القائمة بنفس الاسم العربي أو الإنجليزي." (a deactivated value counts: activate it instead)
- Status: Ready on `feature/hr-p1`

### EditLookup
- Verb / Route: `POST api/Lookups/EditLookup`
- Permission: `HrSettings.Manage`
- Request: `id` (int, required), `nameAr`, `nameEn` (as in `AddLookup`), `sortOrder` (int, required, from 1), `countryCode` (as in `AddLookup`; send the current one to keep it: an empty value makes it a value of every country). Works on system values too: their `systemKey` stays
- Response data: `null`; `message` "The value was edited successfully." / "تم تعديل القيمة بنجاح."
- Errors: 400 `errors.id`, `errors.nameAr`, `errors.nameEn`, `errors.sortOrder`, `errors.countryCode`; 403; 404; 409 "Another value in this list already has this Arabic or English name."
- Status: Ready on `feature/hr-p1`

### SetActive
- Verb / Route: `POST api/Lookups/SetActive`
- Permission: `HrSettings.Manage`
- Request: `id` (int, required), `isActive` (bool)
- Response data: `null`; `message` "The value was deactivated." / "تم إيقاف القيمة." or "The value was activated." / "تم تفعيل القيمة." Sending the current state changes nothing
- Errors: 400 `errors.id`; 403; 404; 409 "A system value cannot be deactivated." / "لا يمكن إيقاف قيمة من قيم النظام."
- Status: Ready on `feature/hr-p1`

## Files

Every HR file is private. Endpoints that hold a file (documents, contracts, letters, request attachments, payslips, CVs) return its **stored name** only, such as `"3f2a9c0d4b5e4f6a8b7c6d5e4f3a2b1c.pdf"`, with the original name in a separate field of that endpoint. To show or download files, send their stored names to `SignUrls` and use the URLs it returns in `img src`, `a href`, or a download: they work without a token for 30 minutes. Sign again when a URL has expired (`Open` answers 401) or when the page is opened again; do not keep URLs.

**Uploads** (the endpoints come with their parts): `multipart/form-data`, the file in its form field with the other fields beside it. Accepted files:

| Kind | Extensions | Largest |
|---|---|---|
| Document | `.pdf`, `.doc`, `.docx`, `.xls`, `.xlsx`, `.jpg`, `.jpeg`, `.png` | 10 MB |
| Image | `.jpg`, `.jpeg`, `.png`, `.webp` | 5 MB |

A refused file answers 400 with the reason under the file's field name (`errors.file`), one of:
- "The file is empty." / "الملف فارغ."
- "The file name is longer than 255 characters." / "اسم الملف أطول من 255 حرفاً."
- "This file type is not allowed for security reasons." / "نوع الملف غير مسموح لأسباب أمنية." (a script or page type anywhere in the name, such as `x.exe.pdf` or `x.svg`)
- "This file extension is not allowed here." / "امتداد الملف غير مسموح هنا."
- "The file is larger than the allowed size (10 MB)." / "حجم الملف أكبر من الحد المسموح (10 ميجابايت)." (the kind's limit)
- "The file content does not match its extension." / "محتوى الملف لا يطابق امتداده." (a renamed file)

A request larger than the largest file plus 1 MB cannot be read: 400 with `errors.body` "The request is larger than allowed. The largest file allowed is 10 MB." / "حجم الطلب أكبر من المسموح. أقصى حجم للملف 10 ميجابايت.". Check the size in the browser before uploading. The limits are the installation's settings; the numbers above are the defaults.

### SignUrls
- Verb / Route: `POST api/Files/SignUrls`
- Permission: token; each file's own rule decides (a System Admin may open every file; anyone else only the files their screen shows them)
- Request: `names` (array of stored names, required, 1 to 200, each up to 100 characters)
- Response data: one entry per name, in the same order: `name` (as sent), `url` (the URL to use, or `null` when the file does not exist or the user may not open it: the two look the same on purpose), `expiresAt` (date and time with offset, or `null`); `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.names` "This field is required." (no names) or "At most 200 files can be requested at once." / "يمكن طلب 200 ملف على الأكثر في المرة الواحدة."; 400 `errors["names[1]"]` "The value of this field is not valid." for an empty or too long name; 401
- Status: Ready on `feature/hr-p1`

```json
{ "isDone": true, "message": "Request completed successfully.", "statusCode": 0, "outId": 0, "totalCount": null,
  "data": [
    { "name": "3f2a9c0d4b5e4f6a8b7c6d5e4f3a2b1c.pdf",
      "url": "https://hr.example.com/api/Files/Open?name=3f2a9c0d4b5e4f6a8b7c6d5e4f3a2b1c.pdf&user=8d1e...&expires=1796601600&signature=Qm9...",
      "expiresAt": "2026-12-07T10:30:00+00:00" },
    { "name": "0b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e.png", "url": null, "expiresAt": null } ] }
```

### Open
- Verb / Route: `GET api/Files/Open?name=&user=&expires=&signature=` (the whole URL comes from `SignUrls`; never build it)
- Permission: none (no token); the URL's signature
- Response: the file itself (not the envelope), shown in the browser (`Content-Disposition: inline` with the original name; add the `download` attribute to a link to save it instead). Range requests are supported (large PDF files)
- Errors (envelope): 401 "The file link has expired. Open the file from the page again." / "انتهت صلاحية رابط الملف. افتح الملف من الصفحة مرة أخرى." (sign again); 401 "The file link is not valid." / "رابط الملف غير صالح." (a changed URL, or the user was deactivated or their permissions changed since signing: sign again); 404 when the file was removed
- Status: Ready on `feature/hr-p1`

## Notifications

The bell and its settings. Every endpoint needs a token and works on the signed-in user's own notifications only.

**Real time:** connect the SignalR client to `/hubs/notifications` with the access token (`accessTokenFactory`; the client sends it as `?access_token=`). The server calls two methods on the client:
- `ReceiveNotification` with a `NotificationVM` (below), in the user's own language (`preferredLanguage`). Add it to the bell and raise the unread count by one.
- `NotificationsRead` with `{ "unreadCount": 3 }` after the user marks notifications read in another tab: set the count.

The client calls nothing on the hub. Reconnect with a fresh token after a refresh; a connection is refused (401) for an ended session.

The notification object (`NotificationVM`): `id` (int), `type` (string, such as `HrRequestApproved`; types are added with their parts: `DocumentExpiring` from P3-A7, see Documents; `ContractExpiring` from P3-A8, see Contracts), `text` (ready to show, in the request language for the list and the user's language for a push), `params` (object of strings used in the text, such as `{ "request": "LV-1031" }`), `entityType` and `entityId` (the record to open, or `null`; open it through its own endpoint, which checks access again, and show a safe message on 403 or 404), `actorName` (the user whose action raised it, or `null` for a scheduled job), `isRead`, `createdAt` (UTC, without an offset).

```json
{ "id": 812, "type": "HrRequestApproved", "text": "System Admin approved the request LV-1031", "params": { "request": "LV-1031" },
  "entityType": "HrRequest", "entityId": 1031, "actorName": "System Admin", "isRead": false, "createdAt": "2026-12-07T09:12:44.513" }
```

### GetMyNotifications
- Verb / Route: `POST api/Notifications/GetMyNotifications`
- Permission: token
- Request: `pageNumber` (from 1, default 1), `pageSize` (1 to 100, default 10), `unreadOnly` (bool, default `false`). Always newest first
- Response data: `notifications` (array of `NotificationVM`), `unreadCount` (all the user's unread, for the bell's badge); `totalCount` is the number of notifications in the list (all, or unread with `unreadOnly`); `message` "Request completed successfully."
- Errors: 400 `errors.pageNumber`, `errors.pageSize` "The value of this field is not valid."; 401
- Status: Ready on `feature/hr-p1`

### MarkRead
- Verb / Route: `POST api/Notifications/MarkRead`
- Permission: token
- Request: `ids` (array of notification ids, up to 500) or `all: true` (every unread notification of the user). Ids of notifications that are already read or not the user's are ignored
- Response data: `null`; the unread count left in `outId`; `message` "The notifications were marked as read." / "تم تعليم الإشعارات كمقروءة."
- Errors: 400 `errors.ids` "This field is required." when neither is sent; 401
- Status: Ready on `feature/hr-p1`

### GetMySettings
- Verb / Route: `GET api/Notifications/GetMySettings`
- Permission: token
- Request: -
- Response data: the 7 groups of the settings screen in order: `group` (key), `name` (request language), `isEnabled`, `isMandatory` (show the switch on and disabled, with "Mandatory by company policy")
- Errors: 401
- Status: Ready on `feature/hr-p1`

Groups: `AwaitingDecision` (a request awaiting your decision, mandatory), `RequestDecision` (a decision on your request), `EscalationAndDelegation` (an escalated or delegated approval, mandatory), `Expiry` (a document, contract, or probation period about to end), `Payslip`, `Appraisal`, `ChecklistItem` (an onboarding or clearance item assigned to you). Which groups are mandatory is an HR setting.

### SaveMySettings
- Verb / Route: `POST api/Notifications/SaveMySettings`
- Permission: token
- Request: `settings` (array, required): `group` (a key above), `isEnabled` (bool). Send only the groups that changed, or all; a group not sent keeps its value
- Response data: `null`; `message` "The notification settings were saved." / "تم حفظ إعدادات الإشعارات."
- Errors: 400 `errors.settings` "This field is required."; 400 `errors["settings[0].group"]` "The value of this field is not valid." for an unknown group; 409 "This notification type is mandatory and cannot be turned off." / "هذا النوع من الإشعارات إلزامي ولا يمكن إيقافه." (nothing is saved); 409 "The record was changed by someone else. Reload it and try again." when the same user saves twice at once; 401
- Status: Ready on `feature/hr-p1`

## Audit

The audit log (every create, update, and delete, with old and new values) and the log of views of sensitive data. Both are only ever added to. Permission: `HrAudit.View` (the System Admin by default).

### GetAuditLog
- Verb / Route: `POST api/Audit/GetAuditLog`
- Permission: `HrAudit.View`
- Request: all optional: `entityType` (the record type, such as `Lookup`, `ApplicationUser`, `ApplicationRole`; ``IdentityUserRole`1`` is a user's role and ``IdentityRoleClaim`1`` a role's permission), `entityId` (string: the record id; a user role is `userId,roleId`), `userId` (who made the change), `from`, `to` (`yyyy-MM-dd`, UTC days, both included), `pageNumber` (from 1, default 1), `pageSize` (1 to 100, default 20). Newest first
- Response data: array of entries: `id`, `entityType`, `entityId`, `action` (`Created`, `Updated`, `Deleted`; a soft delete is `Deleted`), `changes` (array of `field`, `old`, `new`: `old` is `null` on create and `new` on delete; a password or an encrypted value is `"***"`), `userId` and `userName` (both `null` for a change made by the system: the first setup or a scheduled job), `at` (UTC, without an offset); `totalCount`
- Errors: 400 `errors.pageNumber`, `errors.pageSize`, `errors.to` (before `from`), or a date that is not `yyyy-MM-dd`; 401; 403
- Status: Ready on `feature/hr-p1`

```json
{ "id": 4120, "entityType": "Lookup", "entityId": "102", "action": "Updated",
  "changes": [ { "field": "NameAr", "old": "طابعة", "new": "طابعة ليزر" }, { "field": "SortOrder", "old": "7", "new": "3" } ],
  "userId": "36fb7f18-1fe4-47db-9a47-4d3156cb0050", "userName": "admin", "at": "2026-12-07T09:12:44.513" }
```

### GetSensitiveViews
- Verb / Route: `POST api/Audit/GetSensitiveViews`
- Permission: `HrAudit.View`
- Request: all optional: `employeeId` (int), `userId` (who viewed), `from`, `to`, `pageNumber`, `pageSize` (as above). Newest first
- Response data: array of `id`, `employeeId`, `fieldGroup` (`Identity`, `Bank`, `SalaryPackage`, `Payslip`), `endpoint` (the request that showed the data, such as `POST /api/Employees/GetEmployeeById`), `userId`, `userName`, `at`; `totalCount`. Rows appear from the employee parts on (phase 3)
- Errors: as `GetAuditLog`
- Status: Ready on `feature/hr-p1`

## Settings

The settings screen (ش26: general, alerts, retention, the phases switched on, and the tab "الشركات والدول"). An installation holds several companies whose branches can be in different countries. A **system setting** has one value for the installation (the currency, the code pattern, the alerts, ...). A **country setting** has one value per supported country (`EG`, `SA`), and an employee follows the value of their branch's country; both countries start from their templates. A change never overwrites a value: it adds a new value from a start day (today, or a later day), and the history stays (per country for a country setting).

The setting object (`SettingVM`): `key` (such as `General.Currency`), `name` (request language), `section`, `scope` (`System` or `Country`), `country` (`EG` or `SA` for a country setting, `null` for a system setting), `type` (`Text`, `Integer`, `Boolean`, `Choice`, `MultiChoice`, `Currency`, `CodePattern`), `options` (for `Choice` and `MultiChoice`: array of `value` and `name`; `null` otherwise), `min`, `max` (for `Integer`), `value` (text: `true`/`false` for a boolean, values joined with `,` for several, in the options' order), `effectiveFrom` (`yyyy-MM-dd`, or `null` for the value the installation started with), `changedBy` (user name) and `changedAt` (UTC), both `null` for a starting value, `scheduledValue` and `scheduledFrom` (a saved value that starts on a later day, or `null`).

Keys by section:
- `general`: `General.Currency` (system: three letters, `USD` to start; one currency for all companies), `General.WeeklyOffDays` (country setting: days, `Sunday` to `Saturday`), `General.DefaultLanguage` (`ar` / `en`), `General.ShowHijriDates` (display only), `General.EmployeeCodePattern` (such as `EMP-{0000}`: one placeholder of zeros, up to 30 characters), `General.RequireNamesInBothLanguages` (yes/no, `true` to start: whether organization records need both names, see Organization), `Leave.TaskCoverage` (`WarnOnly`, `ReasonRequired`, `OwnerRequired`), `Org.HeadcountOverflow` (`Warn` to start, or `Block`: whether filling a position beyond its approved headcount only warns or is refused; it takes effect when employees fill positions, Phase 3), `Hiring.RequiredFields` (several of `Phone`, `LineManager`, `EmploymentType`, `CostCenter`, `FirstContract`: the create-employee fields required beyond the fixed ones; `LineManager,EmploymentType` to start), `Hiring.AllowDrafts` (yes/no, `true` to start: whether an employee being created can be saved as a draft), `Hiring.ProbationDays` (country setting, 1 to 180, `90` to start in both countries: the default probation of a new employee of a branch in the country), `Identity.NationalIdLength` and `Identity.ResidencePermitLength` (country settings, 0 to 30: the digits of the national id and of the residence permit of an employee of a branch in the country; `0` accepts 5 to 20 letters or digits; Egypt `14` and `0`, Saudi Arabia `10` and `10` to start), `Import.MaxRows` (10 to 1000, `300` to start: the most rows of one employee import file, see Employee import)
- `alerts`: `Alerts.DocumentExpiryDays` (1 to 365), `Alerts.ContractExpiryDays` (1 to 365), `Alerts.ProbationEndDays` (1 to 180), `Alerts.MandatoryNotificationGroups` (the notification groups users cannot switch off; see Notifications)
- `retention`: `Retention.YearsAfterLeaving` (1 to 50), `Retention.Action` (`Archive`, `Anonymize`)
- `features`: `Features.Organization`, `Features.Employees`, `Features.Requests`, `Features.Leave`, `Features.Offboarding`, `Features.Dashboard`, `Features.Attendance`, `Features.Timesheets`, `Features.PayrollSetup`, `Features.Payroll`, `Features.Performance`, `Features.Recruitment`, `Features.SmartReports`, `Features.DoneIntegration` (booleans, named after the phase)

**Saving is two steps:** send the form to `PreviewChanges`, show the list of changes to confirm, then send the same body to `SaveSettings`.

### GetSettings
- Verb / Route: `GET api/Settings/GetSettings?section={section}&country={country}`
- Permission: `HrSettings.Manage`
- Request: `section` (query, required: `general`, `alerts`, `retention`, `features`), `country` (query, optional, `EG` or `SA`: the country settings of that country only; without it each country setting comes once per country, Egypt first)
- Response data: array of `SettingVM` in screen order; system settings always
- Errors: 400 `errors.section`; 400 `errors.country` for another country; 401; 403; 404 for an unknown section
- Status: Ready on `feature/hr-p1`

```json
{ "key": "General.Currency", "name": "System currency", "section": "general", "scope": "System", "country": null, "type": "Currency",
  "options": null, "min": null, "max": null, "value": "USD", "effectiveFrom": null, "changedBy": null, "changedAt": null,
  "scheduledValue": null, "scheduledFrom": null }
{ "key": "General.WeeklyOffDays", "name": "Weekly days off", "section": "general", "scope": "Country", "country": "SA", "type": "MultiChoice",
  "options": [{ "value": "Sunday", "name": "Sunday" }, "..."], "min": null, "max": null, "value": "Thursday,Friday",
  "effectiveFrom": "2026-12-07", "changedBy": "admin", "changedAt": "2026-12-07T12:20:31.402", "scheduledValue": null, "scheduledFrom": null }
```

### PreviewChanges
- Verb / Route: `POST api/Settings/PreviewChanges`
- Permission: `HrSettings.Manage`
- Request: `settings` (array, required, up to 100: `key`, `country` (required for a country setting, `EG` or `SA`; leave it out for a system setting), `value` as text), `effectiveFrom` (`yyyy-MM-dd`, optional: today when not sent; never before today). Send the whole form or only what changed
- Response data: the changes the save would make, nothing saved: array of `key`, `name`, `section`, `country` (`null` for a system setting), `oldValue` (the value in force on the start day), `newValue` (as it will be stored: "egp" becomes `EGP`), `effectiveFrom`. A value equal to the one in force is not listed; an empty array means nothing would change
- Errors: 400 `errors.settings`; 400 `errors["settings[0].key"]` for an unknown key and `errors["settings[0].value"]` "The value of this field is not valid." for a value the setting does not accept; 400 `errors["settings[0].country"]` for a country setting without a supported country, or a system setting with a country; 400 `errors.effectiveFrom` "The start date cannot be before today." / "تاريخ بدء السريان لا يمكن أن يكون قبل اليوم."; 401; 403; 409 "The system currency cannot change after grades exist, because their salary bands are amounts in it." / "لا يمكن تغيير عملة السيستم بعد إضافة الدرجات، لأن نطاقات أجورها مبالغ بهذه العملة." when `General.Currency` would change and a grade exists (P2-A3)
- Status: Ready on `feature/hr-p1`

### SaveSettings
- Verb / Route: `POST api/Settings/SaveSettings`
- Permission: `HrSettings.Manage`
- Request: as `PreviewChanges`
- Response data: the changes saved (as `PreviewChanges`); `message` "The settings were saved." / "تم حفظ الإعدادات.", or "There are no changes to save." / "لا توجد تغييرات لحفظها." with an empty array
- Errors: as `PreviewChanges`
- Status: Ready on `feature/hr-p1`

### GetCountries
- Verb / Route: `GET api/Settings/GetCountries`
- Permission: `HrSettings.Manage`
- Request: -
- Response data: the supported countries (tab "الشركات والدول"): `code` (`EG`, `SA`), `name` (request language: Egypt / مصر, Saudi Arabia / السعودية), `settings` (array of `SettingVM`: the country settings in force for that country). Save a change with `SaveSettings` and the country. The companies table of the tab comes from `Org/GetCompanies`, with each company's branches, their cities and countries in `branches`
- Errors: 401, 403
- Status: Ready on `feature/hr-p1`

### GetEnabledFeatures
- Verb / Route: `GET api/Settings/GetEnabledFeatures`
- Permission: token (any signed-in user)
- Request: -
- Response data: array of the 14 phases that can be switched off: `phase` (2 to 15), `key`, `name` (request language), `isEnabled`. Hide the menus of a phase that is off; its endpoints answer 404
- Errors: 401
- Status: Ready on `feature/hr-p1`

**Background jobs dashboard** (System Admin only, for support, not for the frontend): open `/hangfire?access_token={accessToken}` in the browser. It is on in Development, and elsewhere only when the installation sets `Hangfire:DashboardEnabled`.

## Organization

The companies and the organization structure: sectors, departments, cost centers, positions, grades, and branches (ش13 "القطاعات والإدارات" and its tab "الشركات والفروع", ش14 "الوظائف والدرجات", ش15 "المواقع والفروع", the company choice in the header, and the companies table of the settings tab "الشركات والدول"). Phase 2: when the installation switches off `Features.Organization`, every `Org` endpoint answers 404. Any signed-in user reads (dropdowns, letters); `HrOrg.Manage` changes.

**Names:** every organization record has `nameAr` and `nameEn`. The system setting `General.RequireNamesInBothLanguages` (see Settings) decides whether both are required (the start value) or one is enough. When one is empty it is `null`, and `name` (in the request language) shows the other one, so always display `name`. Records are never deleted: they are deactivated, keep their code, and stay in the records that hold them.

**Codes:** English letters, digits, `-` and `_`, up to 20 characters, kept as typed. Uniqueness ignores letter case (`tech` is taken when `TECH` exists, also by an inactive record).

**Company filter:** the lists HR uses take an optional `companyId` (the header choice; leave it out for "all companies"). It filters the list only; it never limits what a user may see.

**Employee counts:** an employee counts when their service status is Onboarding, Probation, Active, or Suspended and their job record is in force today (started on or before today, not ended). A terminated or resigned employee, a record that ended, and a record that starts later are not counted.

**Heads:** a sector manager or a department head (`headEmployeeId`) is an employee counted (as above) in the record's company. A newly chosen head that is not is refused: 400 `errors.headEmployeeId` "Choose an employee in service of this company." / "اختر موظفًا في الخدمة تابعًا لهذه الشركة."; `0` is "The value of this field is not valid.". A head kept unchanged on an edit is not checked again (one who has left service stays until changed). Send `null` to remove the head. Choose the employee from the employee lists (P3-A3).

**Deactivation:** a record that active records still use is not deactivated. `Get...Impact` shows what uses it, and a refused deactivation returns the same object in `data` with a 409, so the screen can show the steps without a second call.

The impact object: `canDeactivate` (bool), `blockers` (array of `type`, `count`, `step`: the localized step that handles it), plus the counts of the record type. Blocker types so far: `Sectors`, `CostCenters`, `Locations`, `Employees` (company); `Departments`, `Employees` (sector); `SubDepartments`, `Positions`, `Employees` (department); `Employees` (branch); later parts add their own (devices of branches).

### GetCompanies
- Verb / Route: `GET api/Org/GetCompanies?includeInactive={bool}`
- Permission: token only (any signed-in user)
- Request: `includeInactive` (bool, query, optional, default `false`: `true` for the companies tabs, `false` for the header choice and dropdowns)
- Response data: array sorted by `name` of `id`, `code`, `name` (request language), `nameAr`, `nameEn`, `headquartersCity` (text or `null`), `isActive`, `sectorCount` (its active sectors), `sectorNames` (the names of its active sectors in the request language, sorted: the column "القطاعات" of the tab "الشركات والفروع"), `branches` (its active branches sorted by name, each `id`, `name` (request language), `city`, `country` (`EG` or `SA`), `countryName` (request language): the column "الفروع" of the settings tab "الشركات والدول" shows the cities and "الدول" each country once, and the branches line of the org chart shows "city (countryName)", such as "القاهرة (مصر)"), `employeeCount` (its employees, see "Employee counts"); `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.includeInactive` for a value that is not `true` or `false`; 401
- Status: Ready on `feature/hr-p3`

```json
{ "id": 2, "code": "ELITE", "name": "شركة النخبة للتقنية", "nameAr": "شركة النخبة للتقنية", "nameEn": "Elite Tech",
  "headquartersCity": "القاهرة", "isActive": true, "sectorCount": 2, "sectorNames": ["القطاع الإداري", "قطاع التقنية"],
  "branches": [{ "id": 1, "name": "المقر الرئيسي – القاهرة", "city": "القاهرة", "country": "EG", "countryName": "مصر" },
               { "id": 2, "name": "فرع الرياض", "city": "الرياض", "country": "SA", "countryName": "السعودية" }], "employeeCount": 0 }
```

### GetCompany
- Verb / Route: `GET api/Org/GetCompany?id={id}`
- Permission: token only (any signed-in user)
- Request: `id` (int, query, required)
- Response data: `id`, `code`, `name` (request language), `nameAr`, `nameEn`, `headquartersCity`, `isActive`, `logoName` (the stored name to pass to `Files/SignUrls`, or `null` when there is no logo), `logoOriginalName`, `printHeaderAr`, `printHeaderEn`, `printFooterAr`, `printFooterEn` (text or `null`: the header and footer printed on the letters and payslips of its employees, in each language); `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.id`; 401; 404 when the company does not exist
- Status: Ready on `feature/hr-p2`

```json
{ "id": 2, "code": "ELITE", "name": "Elite Tech", "nameAr": "شركة النخبة للتقنية", "nameEn": "Elite Tech", "headquartersCity": "القاهرة",
  "isActive": true, "logoName": "3f2b9c0d6a1e4f7b8c5d2e9a1b4c7d0e.png", "logoOriginalName": "logo.png",
  "printHeaderAr": "ترويسة عربية", "printHeaderEn": "English header", "printFooterAr": null, "printFooterEn": null }
```

### AddCompany
- Verb / Route: `POST api/Org/AddCompany`, body `multipart/form-data` (not JSON)
- Permission: `HrOrg.Manage`
- Request: `nameAr`, `nameEn` (text, up to 200, each unique among companies; required as in Names), `code` (required, unique, see Codes), `headquartersCity` (text, optional, up to 100), `printHeaderAr`, `printHeaderEn`, `printFooterAr`, `printFooterEn` (text, optional, up to 500 each), `logo` (file, optional: the Image kind of Files, `.jpg`, `.jpeg`, `.png`, `.webp`, 5 MB by default). The company is added active. It has no country: each of its branches has one (locations, P2-A4)
- Response data: `null`; the new company's id in `outId`; `message` "Company added." / "تمت إضافة الشركة بنجاح."
- Errors: 400 `errors.nameAr` / `errors.nameEn` "This field is required." (both names required) or "Enter the name in Arabic or English." / "أدخل الاسم بالعربي أو الإنجليزي." on both fields (one name is enough, none sent); 400 "The value of this field is not valid." on a name over 200, a city over 100, or a print text over 500 characters; 400 `errors.code` "This field is required." or "Use English letters, digits, - and _ only, up to 20 characters." / "استخدم حروفًا إنجليزية وأرقامًا و- و_ فقط، بحد أقصى 20 حرفًا."; 400 `errors.logo` with the reason the file was refused (type, size, content, as in Files; nothing is added); 401; 403; 409 "Another company already has this code." / "توجد شركة أخرى بنفس الرمز."; 409 "Another company already has this Arabic or English name." / "توجد شركة أخرى بنفس الاسم العربي أو الإنجليزي." (an inactive company counts: activate it instead)
- Status: Ready on `feature/hr-p2`

### EditCompany
- Verb / Route: `POST api/Org/EditCompany`, body `multipart/form-data` (not JSON)
- Permission: `HrOrg.Manage`
- Request: `id` (int, required), the fields of `AddCompany`, and `removeLogo` (`true` / `false`, optional). Every text field is replaced: send the current values of the fields not changed, an empty field clears it. The logo stays unless `logo` is sent (it replaces the old one) or `removeLogo` is `true`. A replaced or removed logo stays on the letters already issued with it. An inactive company can be edited
- Response data: `null`; `message` "Company details saved." / "تم حفظ بيانات الشركة."
- Errors: as `AddCompany`; 400 `errors.id`; 400 `errors.removeLogo` "Upload a new logo or remove the current one, not both." / "ارفع شعارًا جديدًا أو احذف الحالي، وليس الاثنين معًا."; 404 when the company does not exist
- Status: Ready on `feature/hr-p2`

### SetCompanyActive
- Verb / Route: `POST api/Org/SetCompanyActive`
- Permission: `HrOrg.Manage`
- Request: `id` (int, required), `isActive` (bool). Sending the current state changes nothing and succeeds. Before deactivating, show `GetCompanyImpact`
- Response data: `null`; `message` "Company activated." / "تم تفعيل الشركة." or "Company deactivated." / "تم إيقاف الشركة."
- Errors: 400 `errors.id`; 401; 403; 404 when the company does not exist; 409 "This company has active sectors, cost centers, or branches. Move or deactivate them first." / "هذه الشركة لها قطاعات أو مراكز تكلفة أو فروع نشطة. انقلها أو أوقفها أولًا." with the `GetCompanyImpact` object in `data`; 409 "The last active company cannot be deactivated." / "لا يمكن إيقاف آخر شركة نشطة."
- Status: Ready on `feature/hr-p3`

### GetCompanyImpact
- Verb / Route: `GET api/Org/GetCompanyImpact?id={id}`
- Permission: token only (any signed-in user)
- Request: `id` (int, query, required)
- Response data: the impact object with `sectors` (all), `activeSectors`, `costCenters` (all), `activeCostCenters`, `locations` (all its branches), `activeLocations`, `employees` (see "Employee counts"); blocker `Sectors` while it has active sectors, step "Deactivate its active sectors (2), or move the ones without departments to another company." / "أوقف قطاعاتها النشطة (2)، أو انقل ما ليس فيه إدارات منها إلى شركة أخرى."; blocker `CostCenters` while it has active cost centers, step "Deactivate its active cost centers (1)." / "أوقف مراكز تكلفتها النشطة (1)."; blocker `Locations` while it has active branches, step "Deactivate its active branches (2)." / "أوقف فروعها النشطة (2)."; blocker `Employees` while it has employees, step "Transfer its employees (1) to another company or end their service." / "انقل موظفيها (1) إلى شركة أخرى أو أنهِ خدمتهم."
- Errors: 400 `errors.id`; 401; 404 when the company does not exist
- Status: Ready on `feature/hr-p3`

```json
{ "sectors": 3, "activeSectors": 2, "costCenters": 1, "activeCostCenters": 1, "locations": 2, "activeLocations": 2, "employees": 0, "canDeactivate": false,
  "blockers": [{ "type": "Sectors", "count": 2, "step": "Deactivate its active sectors (2), or move the ones without departments to another company." },
               { "type": "CostCenters", "count": 1, "step": "Deactivate its active cost centers (1)." },
               { "type": "Locations", "count": 2, "step": "Deactivate its active branches (2)." }] }
```

The sector object (`SectorVM`): `id` (int), `companyId`, `companyName` (request language), `code`, `name` (request language: use it in dropdowns), `nameAr`, `nameEn` (for the edit form; one may be `null`, see Names), `isActive`, `departmentCount` (all its departments, inactive included: the column "عدد الإدارات"), `employeeCount` (employees in its departments: the column "الموظفون"), `headEmployeeId` and `headName` (the sector manager, "مدير القطاع", or `null`).

```json
{ "id": 1, "companyId": 2, "companyName": "شركة النخبة للتقنية", "code": "TECH", "name": "قطاع التقنية",
  "nameAr": "قطاع التقنية", "nameEn": "Technology", "isActive": true, "departmentCount": 3, "employeeCount": 0 }
```

### GetSectors
- Verb / Route: `GET api/Org/GetSectors?companyId={id}&includeInactive={bool}`
- Permission: token only (any signed-in user)
- Request: `companyId` (int, query, optional: one company's sectors; leave it out for all companies), `includeInactive` (bool, query, optional, default `false`: `true` for the sectors tab, `false` for dropdowns)
- Response data: array of `SectorVM` sorted by `companyName`, then `name`; `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.companyId` for 0 or less; 400 `errors.includeInactive` for a value that is not `true` or `false`; 401
- Status: Ready on `feature/hr-p3`

### AddSector
- Verb / Route: `POST api/Org/AddSector`
- Permission: `HrOrg.Manage`
- Request: `companyId` (int, required: an active company), `nameAr`, `nameEn` (string, up to 200, each unique among the sectors of the same company; required as in Names), `code` (string, required, unique in the installation, see Codes). `headEmployeeId` (int, optional: the sector manager, see "Heads"). The sector is added active
- Response data: `null`; the new sector's id in `outId`; `message` "Sector added." / "تمت إضافة القطاع بنجاح."
- Errors: 400 per name field as in `AddCompany`; 400 `errors.code` as in `AddCompany`; 400 `errors.companyId` "This field is required." when missing, or "Choose an active company." / "اختر شركة نشطة." for a company that does not exist or is inactive; 401; 403; 409 "Another sector already has this code." / "يوجد قطاع آخر بنفس الرمز." (in any company); 409 "Another sector of this company already has this Arabic or English name." / "يوجد قطاع آخر في نفس الشركة بنفس الاسم العربي أو الإنجليزي." (an inactive sector counts: activate it instead)
- Status: Ready on `feature/hr-p3`

### EditSector
- Verb / Route: `POST api/Org/EditSector`
- Permission: `HrOrg.Manage`
- Request: `id` (int, required), `companyId`, `nameAr`, `nameEn`, `code` (as in `AddSector`). Changing `companyId` moves the sector to that company (it must be active, and the names are checked in it); a sector with departments, active or not, stays in its company. An inactive sector can be edited, and keeps its company even when that company is inactive
- Response data: `null`; `message` "Sector updated." / "تم تعديل القطاع بنجاح."
- Errors: as `AddSector`; 400 `errors.companyId` "This sector has departments, so it stays in its company." / "هذا القطاع فيه إدارات، فيبقى في شركته."; 400 `errors.id`; 404 when the sector does not exist
- Status: Ready on `feature/hr-p3`

### SetSectorActive
- Verb / Route: `POST api/Org/SetSectorActive`
- Permission: `HrOrg.Manage`
- Request: `id` (int, required), `isActive` (bool). Sending the current state changes nothing and succeeds. Before deactivating, show `GetSectorImpact`
- Response data: `null`; `message` "Sector activated." / "تم تفعيل القطاع." or "Sector deactivated." / "تم إيقاف القطاع."
- Errors: 400 `errors.id`; 401; 403; 404 when the sector does not exist; 409 "This sector's company is inactive. Activate the company first." / "شركة هذا القطاع موقوفة. فعّل الشركة أولًا." when activating it; 409 "This sector has active departments. Move or deactivate them first." / "هذا القطاع فيه إدارات نشطة. انقلها أو أوقفها أولًا." with the `GetSectorImpact` object in `data` when deactivating it
- Status: Ready on `feature/hr-p3`

### GetSectorImpact
- Verb / Route: `GET api/Org/GetSectorImpact?id={id}`
- Permission: token only (any signed-in user)
- Request: `id` (int, query, required)
- Response data: the impact object with `departments` (all its departments, inactive included), `activeDepartments`, `employees` (see "Employee counts"); blocker `Departments` while it has active departments, step "Move its active departments (4) to another sector of the company or deactivate them." / "انقل إداراته النشطة (4) إلى قطاع آخر في الشركة أو أوقفها."; blocker `Employees` while its departments have employees, step "Move its employees (3) to another sector with a job change." / "انقل موظفيه (3) إلى قطاع آخر بتغيير وظيفي."; `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.id`; 401; 404 when the sector does not exist
- Status: Ready on `feature/hr-p3`

```json
{ "departments": 4, "activeDepartments": 4, "employees": 0, "canDeactivate": false,
  "blockers": [{ "type": "Departments", "count": 4, "step": "Move its active departments (4) to another sector of the company or deactivate them." }] }
```

**Departments:** each department is in one sector and may have a parent department in the same sector; the tree never loops. A department stays in its sector's company: it moves only to another sector of the same company, and its sub-departments move with it. Its cost center is of the same company. An active department always has an active sector, parent, and cost center: these are chosen only when active, a department is activated only under active ones, and a sector, department, or cost center still in use is not deactivated (409). The code is unique among all departments; each name is unique among the departments with the same sector and parent (two sectors can each have a "Human Resources" department). The department head is an employee in service working for the department's company (see "Heads").

The department object (`DepartmentVM`): `id`, `code`, `name` (request language), `nameAr`, `nameEn`, `companyId`, `companyName` (its sector's company), `sectorId`, `sectorName`, `parentId` and `parentName` (`null` for a department directly under its sector), `costCenterId`, `costCenterCode`, `costCenterName` (`null` without a cost center), `headEmployeeId` and `headName` (the department head, "الرئيس", or `null`), `employeeCount` (its own employees), `isActive`.

```json
{ "id": 2, "code": "D-110", "name": "Human Resources", "nameAr": "الموارد البشرية", "nameEn": "Human Resources",
  "companyId": 2, "companyName": "Elite Tech", "sectorId": 1, "sectorName": "Administration", "parentId": 1, "parentName": "Executive Office",
  "costCenterId": 1, "costCenterCode": "CC-100", "costCenterName": "Top management", "employeeCount": 0, "isActive": true }
```

### GetDepartments
- Verb / Route: `GET api/Org/GetDepartments?companyId={id}&sectorId={id}&isActive={bool}&search={text}`
- Permission: token only (any signed-in user)
- Request (query, all optional): `companyId` (int: the header choice), `sectorId` (int); `isActive` (`true` active only, `false` inactive only, absent both: send `true` for dropdowns, nothing for the status filter "كل الحالات"); `search` (part of the Arabic or English name or of the code, any letter case, up to 200)
- Response data: array of `DepartmentVM` sorted by `companyName`, `sectorName`, then `name`; `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.companyId` / `errors.sectorId` for 0 or less or a value of the wrong type, `errors.isActive` for a value that is not `true` or `false`, `errors.search` over 200 characters; 401
- Status: Ready on `feature/hr-p3`

### GetDepartmentTree
- Verb / Route: `GET api/Org/GetDepartmentTree?companyId={id}&includeInactive={bool}`
- Permission: token only (any signed-in user)
- Request (query, optional): `companyId` (int: one company's sectors; leave it out for all companies), `includeInactive` (bool, default `false`: inactive sectors and departments are left out)
- Response data: array of sectors sorted by `companyName`, then `name`, each `id`, `companyId`, `companyName`, `code`, `name`, `isActive`, and `departments`: a flat list in tree order (each department right after its parent, siblings sorted by name), each node `id`, `code`, `name`, `parentId`, `level` (0 directly under the sector, 1 for its sub-departments, ...), `childCount`, `headName` (the department head, "رئيس الإدارة", or `null`), `employeeCount` (its own employees), `vacantCount` (open places of the department's own active positions: each position's approved headcount minus its holders, never below zero; the org chart badge "N شاغر", hidden at 0), `isActive`. Indent by `level`; expand and collapse by `parentId`. A department whose parent is left out (inactive) is shown at level 0. A sector without departments has an empty list; `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.companyId` for 0 or less; 400 `errors.includeInactive` for a value that is not `true` or `false`; 401
- Status: Ready on `feature/hr-p3`

```json
[ { "id": 1, "companyId": 2, "companyName": "Elite Tech", "code": "ADM", "name": "Administration", "isActive": true, "departments": [
    { "id": 1, "code": "D-100", "name": "Executive Office", "parentId": null, "level": 0, "childCount": 2, "employeeCount": 0, "vacantCount": 1, "isActive": true },
    { "id": 4, "code": "D-120", "name": "Finance", "parentId": 1, "level": 1, "childCount": 0, "employeeCount": 0, "vacantCount": 0, "isActive": true },
    { "id": 2, "code": "D-110", "name": "Human Resources", "parentId": 1, "level": 1, "childCount": 1, "employeeCount": 0, "vacantCount": 0, "isActive": true },
    { "id": 3, "code": "D-111", "name": "Recruitment", "parentId": 2, "level": 2, "childCount": 0, "employeeCount": 0, "vacantCount": 0, "isActive": true } ] } ]
```

### AddDepartment
- Verb / Route: `POST api/Org/AddDepartment`
- Permission: `HrOrg.Manage`
- Request: `nameAr`, `nameEn` (string, up to 200; required as in Names; each unique among the departments with the same sector and parent), `code` (string, required, unique among departments, see Codes), `sectorId` (int, required, an active sector), `parentId` (int, optional: an active department of the same sector), `costCenterId` (int, optional: an active cost center of the sector's company; fill the dropdown with `GetCostCenters?companyId=` the sector's company). `headEmployeeId` (int, optional: the department head, see "Heads"). The department is added active
- Response data: `null`; the new department's id in `outId`; `message` "Department added." / "تمت إضافة الإدارة بنجاح."
- Errors: 400 per name field and `errors.code` as in `AddCompany`; each wrong choice is a 400 on its field, all at once: `errors.sectorId` "Choose an active sector." / "اختر قطاعًا نشطًا." (unknown or inactive); `errors.parentId` "Choose an active parent department." / "اختر إدارة أعلى نشطة." or "The parent department must be in the same sector." / "يجب أن تكون الإدارة الأعلى في نفس القطاع."; `errors.costCenterId` "Choose an active cost center." / "اختر مركز تكلفة نشطًا." or "Choose a cost center of the sector's company." / "اختر مركز تكلفة من شركة القطاع."; 400 "This field is required." on `sectorId` 0 and "The value of this field is not valid." on `parentId` or `costCenterId` 0; 401; 403; 409 "Another department already has this code." / "توجد إدارة أخرى بنفس الرمز." (an inactive department counts); 409 "Another department under the same sector and parent already has this Arabic or English name." / "توجد إدارة أخرى بنفس الاسم العربي أو الإنجليزي في نفس القطاع وتحت نفس الإدارة الأعلى."
- Status: Ready on `feature/hr-p3`

### EditDepartment
- Verb / Route: `POST api/Org/EditDepartment`
- Permission: `HrOrg.Manage`
- Request: `id` (int, required), and the fields of `AddDepartment`. An inactive department can be edited. The active rule applies only to a sector, parent, or cost center that changes: an inactive department keeps its inactive parent or cost center. A new `sectorId` moves the department and all its sub-departments to that sector, which must be of the same company (send `parentId` `null`, or a parent in the new sector)
- Response data: `null`; `message` "Department updated." / "تم تعديل الإدارة بنجاح."
- Errors: as `AddDepartment`; 400 `errors.sectorId` "A department moves only to a sector of its company." / "تنتقل الإدارة إلى قطاع في شركتها فقط."; 400 `errors.parentId` "A department cannot be under itself or one of its sub-departments." / "لا يمكن أن تتبع الإدارة نفسها أو إحدى إداراتها الفرعية."; 400 `errors.id`; 404 when the department does not exist
- Status: Ready on `feature/hr-p3`

### SetDepartmentActive
- Verb / Route: `POST api/Org/SetDepartmentActive`
- Permission: `HrOrg.Manage`
- Request: `id` (int, required), `isActive` (bool). Sending the current state changes nothing and succeeds. Before deactivating, show `GetDepartmentImpact`
- Response data: `null`; `message` "Department activated." / "تم تفعيل الإدارة." or "Department deactivated." / "تم إيقاف الإدارة."
- Errors: 400 `errors.id`; 401; 403; 404 when the department does not exist; 409 "This department has employees, positions, or active sub-departments. Move them first." / "الإدارة عليها موظفون أو وظائف أو إدارات فرعية نشطة. انقلها أولًا." with the `GetDepartmentImpact` object in `data` (deactivating); 409 "Activate the department's sector and parent department first." / "فعّل قطاع الإدارة وإدارتها الأعلى أولًا." and 409 "The department's cost center is inactive. Activate it or choose another cost center first." / "مركز تكلفة الإدارة موقوف. فعّله أو اختر مركز تكلفة آخر أولًا." (activating)
- Status: Ready on `feature/hr-p3`

### GetDepartmentImpact
- Verb / Route: `GET api/Org/GetDepartmentImpact?id={id}`
- Permission: token only (any signed-in user)
- Request: `id` (int, query, required)
- Response data: the impact object with `employees` (see "Employee counts"), `positions` (its active positions), `subDepartments` (all), `activeSubDepartments`; blocker types `Employees` ("Move its employees (n) to another department with a job change." / "انقل موظفيها (n) إلى إدارة أخرى بتغيير وظيفي."), `Positions` ("Move its positions (n) to another department or deactivate them." / "انقل وظائفها (n) إلى إدارة أخرى أو أوقفها."), `SubDepartments` ("Move or deactivate its active sub-departments (n)." / "انقل إداراتها الفرعية النشطة (n) أو أوقفها."); `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.id`; 401; 404 when the department does not exist
- Status: Ready on `feature/hr-p3`

```json
{ "employees": 0, "positions": 0, "subDepartments": 2, "activeSubDepartments": 2, "canDeactivate": false,
  "blockers": [{ "type": "SubDepartments", "count": 2, "step": "Move or deactivate its active sub-departments (2)." }] }
```

**Cost centers:** each belongs to a company and is used by that company's departments, and later by the payroll journal and overtime. The code is unique in the installation; each name is unique among the cost centers of its company (an inactive one counts). A cost center used by an active department is not deactivated, and one that departments use stays in its company. The prototype has no cost centers screen yet; the department form chooses from `GetCostCenters`.

### GetCostCenters
- Verb / Route: `GET api/Org/GetCostCenters?companyId={id}&includeInactive={bool}`
- Permission: token only (any signed-in user)
- Request (query, optional): `companyId` (int: one company's cost centers; send the sector's company for the department form), `includeInactive` (bool, default `false`: `true` for a cost centers list, `false` for dropdowns)
- Response data: array sorted by `companyName`, then `name`, each `id`, `companyId`, `companyName`, `code`, `name` (request language), `nameAr`, `nameEn`, `isActive`, `departmentCount` (active departments that use it); `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.companyId` for 0 or less; 400 `errors.includeInactive` for a value that is not `true` or `false`; 401
- Status: Ready on `feature/hr-p2`

### SaveCostCenter
- Verb / Route: `POST api/Org/SaveCostCenter`
- Permission: `HrOrg.Manage`
- Request: `id` (int, optional: `0` or absent adds, another id edits), `companyId` (int, required: an active company; a cost center keeps its company even when that company is inactive), `nameAr`, `nameEn` (as in Names, each unique among the cost centers of the company), `code` (required, unique, see Codes), `isActive` (bool, optional, default `true`)
- Response data: `null`; the cost center's id in `outId`; `message` "Cost center added." / "تمت إضافة مركز التكلفة بنجاح." or "Cost center updated." / "تم تعديل مركز التكلفة بنجاح."
- Errors: 400 per name field and `errors.code` as in `AddCompany`; 400 `errors.id` for a negative id; 400 `errors.companyId` "This field is required." when missing, "Choose an active company." / "اختر شركة نشطة." for a new company that does not exist or is inactive, or "Departments use this cost center, so it stays in its company." / "إدارات تستخدم مركز التكلفة هذا، فيبقى في شركته."; 401; 403; 404 when the id does not exist; 409 "Another cost center already has this code." / "يوجد مركز تكلفة آخر بنفس الرمز."; 409 "Another cost center of this company already has this Arabic or English name." / "يوجد مركز تكلفة آخر في هذه الشركة بنفس الاسم العربي أو الإنجليزي."; 409 "Active departments use this cost center. Change their cost center first." / "إدارات نشطة تستخدم مركز التكلفة هذا. غيّر مركز تكلفتها أولًا." (deactivating); 409 "This cost center's company is inactive. Activate the company first." / "شركة مركز التكلفة موقوفة. فعّل الشركة أولًا." (activating)
- Status: Ready on `feature/hr-p2`

**Positions:** each position belongs to a department (and so to its company) and has a grade, an approved headcount, and optionally a suggested role. The suggested role is offered when the holder's account is made (Phase 3); it grants nothing by itself, so a position never gives financial access on its own. Each title is unique among the positions of its department (an inactive one counts). A position is added or moved only to an active department and given only an active grade, and activated only while both are active; a department or grade an active position uses is not deactivated (409). A position moves to any active department, also of another company, while it has no holders.

The position object (`PositionVM`): `id`, `name` (title in the request language), `nameAr`, `nameEn`, `companyId`, `companyName` (its department's company), `departmentId`, `departmentCode`, `departmentName`, `gradeId`, `gradeCode`, `gradeName`, `suggestedRoleId` and `suggestedRoleName` (`null` without one), `approvedHeadcount`, `currentHeadcount` (holders: employees in service whose job record in force holds it), `vacantCount` (approved minus current, never below zero), `isActive`. The badge of ش14: "تجاوز" when `currentHeadcount` is above `approvedHeadcount`, "N شاغر" when `vacantCount` is above 0, "مكتمل" otherwise.

```json
{ "id": 2, "name": "HR Specialist", "nameAr": "أخصائي موارد بشرية", "nameEn": "HR Specialist", "companyId": 2, "companyName": "Elite Tech",
  "departmentId": 2, "departmentCode": "D-110", "departmentName": "Human Resources", "gradeId": 2, "gradeCode": "G4", "gradeName": "Senior Specialist",
  "suggestedRoleId": "a1b2...", "suggestedRoleName": "HR Specialist", "approvedHeadcount": 2, "currentHeadcount": 0, "vacantCount": 2, "isActive": true }
```

### GetPositions
- Verb / Route: `GET api/Org/GetPositions?companyId={id}&departmentId={id}&isActive={bool}&search={text}`
- Permission: token only (any signed-in user)
- Request (query, all optional): `companyId` (int: the header choice; the department's company), `departmentId` (int: the positions of one department, such as the hire form after choosing the department); `isActive` (`true` active only, `false` inactive only, absent both: send `true` for dropdowns); `search` (part of the Arabic or English title, any letter case, up to 200)
- Response data: array of `PositionVM` sorted by `companyName`, `departmentName`, then `name`; `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.companyId` / `errors.departmentId` for 0 or less or a value of the wrong type, `errors.isActive` for a value that is not `true` or `false`, `errors.search` over 200 characters; 401
- Status: Ready on `feature/hr-p3`

### AddPosition
- Verb / Route: `POST api/Org/AddPosition`
- Permission: `HrOrg.Manage`
- Request: `nameAr`, `nameEn` (the titles, up to 200; required as in Names; each unique among the positions of the department), `departmentId` (int, required: an active department), `gradeId` (int, required: an active grade, from `GetGrades`), `suggestedRoleId` (string, optional: a role id from `GetRoleOptions`), `approvedHeadcount` (int, required, 1 to 10000). The position is added active
- Response data: `null`; the new position's id in `outId`; `message` "Position added." / "تمت إضافة الوظيفة بنجاح."
- Errors: 400 per name field as in `AddCompany`; each wrong choice is a 400 on its field, all at once: `errors.departmentId` "Choose an active department." / "اختر إدارة نشطة." (unknown or inactive), `errors.gradeId` "Choose an active grade." / "اختر درجة نشطة.", `errors.suggestedRoleId` "Choose an existing role." / "اختر دورًا موجودًا."; 400 "This field is required." on `departmentId` or `gradeId` 0; 400 `errors.approvedHeadcount` "Enter an approved headcount from 1 to 10000." / "أدخل عددًا معتمدًا من 1 إلى 10000."; 401; 403; 409 "Another position of this department already has this Arabic or English title." / "توجد وظيفة أخرى في نفس الإدارة بنفس المسمى العربي أو الإنجليزي."
- Status: Ready on `feature/hr-p2`

### EditPosition
- Verb / Route: `POST api/Org/EditPosition`
- Permission: `HrOrg.Manage`
- Request: `id` (int, required), and the fields of `AddPosition` (send `suggestedRoleId` `null` to remove it). An inactive position can be edited. The active rule applies only to a department or grade that changes: an inactive position keeps its inactive department or grade. A position with holders moves only to a department of its company. Lowering `approvedHeadcount` below the holders follows `Org.HeadcountOverflow`: `Warn` saves and says so in the message, `Block` refuses
- Response data: `null`; `message` "Position updated." / "تم تعديل الوظيفة.", or "Position updated. It now has more holders than its approved headcount." / "تم تعديل الوظيفة. أصبح عدد شاغليها أكبر من العدد المعتمد." (saved over the headcount with `Warn`: show it as a warning)
- Errors: as `AddPosition`; 400 `errors.id`; 404 when the position does not exist; 400 `errors.departmentId` "Employees hold this position, so it stays in its company." / "يشغل موظفون هذه الوظيفة، فتبقى في شركتها."; 409 "This position would have more holders than its approved headcount." / "سيصبح عدد شاغلي الوظيفة أكبر من العدد المعتمد لها." (`Block`)
- Status: Ready on `feature/hr-p3`

### SetPositionActive
- Verb / Route: `POST api/Org/SetPositionActive`
- Permission: `HrOrg.Manage`
- Request: `id` (int, required), `isActive` (bool). Sending the current state changes nothing and succeeds
- Response data: `null`; `message` "Position activated." / "تم تفعيل الوظيفة." or "Position deactivated." / "تم إيقاف الوظيفة."
- Errors: 400 `errors.id`; 401; 403; 404 when the position does not exist; 409 "This position's department is inactive. Activate the department first." / "إدارة الوظيفة موقوفة. فعّل الإدارة أولًا." and 409 "This position's grade is inactive. Activate the grade or choose another one first." / "درجة الوظيفة موقوفة. فعّل الدرجة أو اختر درجة أخرى أولًا." (activating); 409 "Employees hold this position. Move them to another position first." / "يشغل موظفون هذه الوظيفة. انقلهم إلى وظيفة أخرى أولًا." (deactivating with holders)
- Status: Ready on `feature/hr-p3`

### GetRoleOptions
- Verb / Route: `GET api/Org/GetRoleOptions`
- Permission: `HrOrg.Manage` (whoever edits positions fills the suggested role without `HrRoles.Manage`)
- Request: -
- Response data: every role, system roles first, then by name in the request language: `id` (string, the value of `suggestedRoleId`), `name` (request language). No permissions or users: the roles screen keeps those (`Roles/GetRoles`); `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 401; 403
- Status: Ready on `feature/hr-p2`

```json
[ { "id": "7b1e...", "name": "HR Specialist" }, { "id": "c4d2...", "name": "Payroll Officer" } ]
```

**Grades:** a grade has a code, names, and a salary band (minimum, midpoint, maximum) in the system currency (`General.Currency`). The band rises: minimum <= midpoint <= maximum, each zero or more with at most two decimals. Once a grade exists the currency cannot change (see `SaveSettings`), so an amount never changes its meaning. **The bands are restricted data:** only a user with `HrPackage.View` gets the amounts; anyone else gets `null` amounts (show "بيانات مقيدة" in a column "نطاق الأجر", as in the prototype). The code and each name are unique in the installation (an inactive grade counts). A grade an active position uses is not deactivated.

### GetGrades
- Verb / Route: `GET api/Org/GetGrades?includeInactive={bool}`
- Permission: token only (any signed-in user); the band amounts need `HrPackage.View`
- Request (query, optional): `includeInactive` (bool, default `false`: `true` for the grades list, `false` for dropdowns)
- Response data: array sorted by `code`, each `id`, `code`, `name` (request language), `nameAr`, `nameEn`, `minSalary`, `midSalary`, `maxSalary` (numbers, or `null` without `HrPackage.View`), `currency` (the system currency code, such as `USD`; the column "العملة"), `isActive`; `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.includeInactive` for a value that is not `true` or `false`; 401
- Status: Ready on `feature/hr-p2`

```json
[ { "id": 1, "code": "G3", "name": "Specialist", "nameAr": "أخصائي", "nameEn": "Specialist",
    "minSalary": 600, "midSalary": 800, "maxSalary": 1000, "currency": "USD", "isActive": true },
  { "id": 2, "code": "G4", "name": "Senior Specialist", "nameAr": "أخصائي أول", "nameEn": "Senior Specialist",
    "minSalary": null, "midSalary": null, "maxSalary": null, "currency": "USD", "isActive": true } ]
```

The second item is how every grade looks to a user without `HrPackage.View`.

### SaveGrade
- Verb / Route: `POST api/Org/SaveGrade`
- Permission: `HrOrg.Manage` and `HrPackage.View` (nobody writes a band they are not allowed to see; without either the answer is 403)
- Request: `id` (int, optional: `0` or absent adds, another id edits), `code` (required, unique, see Codes), `nameAr`, `nameEn` (as in Names, each unique among grades), `minSalary`, `midSalary`, `maxSalary` (numbers, required, zero or more, at most two decimals, rising), `isActive` (bool, optional, default `true`)
- Response data: `null`; the grade's id in `outId`; `message` "Grade added." / "تمت إضافة الدرجة بنجاح." or "Grade updated." / "تم تعديل الدرجة."
- Errors: 400 per name field and `errors.code` as in `AddCompany`; 400 `errors.id` for a negative id; 400 `errors.minSalary` / `errors.midSalary` / `errors.maxSalary` "The value of this field is not valid." for a negative amount or more than two decimals; 400 `errors.midSalary` "The midpoint cannot be less than the minimum." / "لا يمكن أن يكون الوسط أقل من الحد الأدنى."; 400 `errors.maxSalary` "The maximum cannot be less than the midpoint." / "لا يمكن أن يكون الحد الأقصى أقل من الوسط."; 401; 403; 404 when the id does not exist; 409 "Another grade already has this code." / "توجد درجة أخرى بنفس الرمز."; 409 "Another grade already has this Arabic or English name." / "توجد درجة أخرى بنفس الاسم العربي أو الإنجليزي."; 409 "Active positions use this grade. Change their grade first." / "وظائف نشطة تستخدم هذه الدرجة. غيّر درجتها أولًا." (deactivating); 409 "A change of the system currency is scheduled. Add grades after it takes effect, so their bands are in the new currency." / "يوجد تغيير مجدول لعملة السيستم. أضف الدرجات بعد سريانه حتى تكون نطاقاتها بالعملة الجديدة." (adding while a currency change waits for a later day)
- Status: Ready on `feature/hr-p2`

**Branches (locations):** each branch belongs to a company and is in one supported country (`EG` or `SA`). Its country decides the rules of the employees who work there (leave, holidays, weekly off days, payroll, bank file), so **the company and the country are chosen when the branch is added and never change**: a branch added under the wrong one is deactivated and added again. Each branch has a city (its short label in the org chart and the companies lists), an address, coordinates, and an attendance radius: web check-in (Phase 8) compares the phone's GPS with them, so every branch has them. The time zone is an IANA id (such as `Africa/Cairo`), letter case as written in the IANA list; a branch added without one gets its country's (`EG` `Africa/Cairo`, `SA` `Asia/Riyadh`). Each name is unique among the branches of its company (an inactive one counts). A branch is added only under an active company and activated only while its company is active; a company with active branches is not deactivated (409). ش15 has no field for the time zone and no add button yet: the endpoints support both.

The branch object (`LocationVM`): `id`, `name` (request language), `nameAr`, `nameEn`, `companyId`, `companyName` (request language), `country` (`EG` or `SA`), `countryName` (request language: the columns "الدولة" and "قواعد الدولة"), `city`, `address`, `latitude`, `longitude` (degrees, up to 6 decimals), `attendanceRadius` (whole meters), `timeZone`, `isActive`, `deviceCount` (its biometric devices: "أجهزة البصمة"; `0` until P8-A3), `employeeCount` (its employees: "الموظفون").

```json
{ "id": 1, "name": "المقر الرئيسي – القاهرة", "nameAr": "المقر الرئيسي – القاهرة", "nameEn": "Cairo HQ", "companyId": 2, "companyName": "شركة النخبة للتقنية",
  "country": "EG", "countryName": "مصر", "city": "القاهرة", "address": "التجمع الخامس، القاهرة الجديدة", "latitude": 30.0074, "longitude": 31.4913,
  "attendanceRadius": 150, "timeZone": "Africa/Cairo", "isActive": true, "deviceCount": 0, "employeeCount": 0 }
```

### GetLocations
- Verb / Route: `GET api/Org/GetLocations?companyId={id}&country={code}&isActive={bool}`
- Permission: token only (any signed-in user)
- Request (query, all optional): `companyId` (int: the header choice, or the company chosen in the hire form), `country` (`EG` or `SA`, any letter case), `isActive` (`true` active only, `false` inactive only, absent both: send `true` for dropdowns such as the hire form's "الفرع")
- Response data: array of `LocationVM` sorted by `companyName`, then `name`; `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.companyId` for 0 or less or a value of the wrong type; 400 `errors.country` "The value of this field is not valid." for another country; 400 `errors.isActive` for a value that is not `true` or `false`; 401
- Status: Ready on `feature/hr-p3`

### AddLocation
- Verb / Route: `POST api/Org/AddLocation`
- Permission: `HrOrg.Manage`
- Request: `companyId` (int, required: an active company), `country` (`EG` or `SA`, required, any letter case), `nameAr`, `nameEn` (up to 200; required as in Names; each unique among the company's branches), `city` (text, required, up to 100), `address` (text, required, up to 500), `latitude` (number, required, -90 to 90), `longitude` (number, required, -180 to 180), both with at most 6 decimals (they can be typed when the map fails), `attendanceRadius` (int, required, whole meters, 1 to 10000), `timeZone` (text, optional: an IANA id; empty or absent gives the country's). The branch is added active
- Response data: `null`; the new branch's id in `outId`; `message` "Branch added." / "تمت إضافة الفرع بنجاح."
- Errors: each field is a 400 on its own key, all at once: `errors.companyId` "This field is required." (0) or "Choose an active company." / "اختر شركة نشطة." (unknown or inactive); `errors.country` "This field is required." or "The value of this field is not valid." (another country); per name field as in `AddCompany`; `errors.city` "This field is required." or "The value of this field is not valid." (over 100); `errors.address` "This field is required." or "The value of this field is not valid." (over 500); `errors.latitude` "This field is required." or "Enter a latitude from -90 to 90 with at most 6 decimals." / "أدخل خط عرض من -90 إلى 90 بست خانات عشرية على الأكثر."; `errors.longitude` "This field is required." or "Enter a longitude from -180 to 180 with at most 6 decimals." / "أدخل خط طول من -180 إلى 180 بست خانات عشرية على الأكثر."; `errors.attendanceRadius` "This field is required." or "Enter an attendance radius in whole meters from 1 to 10000." / "أدخل نصف قطر الحضور بالمتر، رقمًا صحيحًا من 1 إلى 10000." (a fraction is a 400 too); `errors.timeZone` "Enter a known IANA time zone, such as Africa/Cairo." / "أدخل منطقة زمنية معروفة بصيغة IANA، مثل Africa/Cairo." (unknown, another letter case, or a Windows name such as `Egypt Standard Time`); 401; 403; 409 "Another branch of this company already has this Arabic or English name." / "يوجد فرع آخر في نفس الشركة بنفس الاسم العربي أو الإنجليزي."
- Status: Ready on `feature/hr-p2`

### EditLocation
- Verb / Route: `POST api/Org/EditLocation`
- Permission: `HrOrg.Manage`
- Request: `id` (int, required), `nameAr`, `nameEn`, `city`, `address`, `latitude`, `longitude`, `attendanceRadius` as in `AddLocation` (all required: the edit dialog of ش15), `timeZone` (optional: absent or empty keeps the branch's own, so the dialog without that field never changes it). `companyId` and `country` are not edited (shown read only in the dialog); sending them changes nothing. A branch of an inactive company, or an inactive branch, can be edited
- Response data: `null`; `message` "Branch updated." / "تم تعديل بيانات الفرع."
- Errors: as `AddLocation` for the fields it takes; 400 `errors.id`; 404 when the branch does not exist
- Status: Ready on `feature/hr-p2`

### SetLocationActive
- Verb / Route: `POST api/Org/SetLocationActive`
- Permission: `HrOrg.Manage`
- Request: `id` (int, required), `isActive` (bool). Sending the current state changes nothing and succeeds
- Response data: `null`; `message` "Branch activated." / "تم تفعيل الفرع." or "Branch deactivated." / "تم إيقاف الفرع."
- Errors: 400 `errors.id`; 401; 403; 404 when the branch does not exist; 409 "This branch's company is inactive. Activate the company first." / "شركة هذا الفرع موقوفة. فعّل الشركة أولًا." (activating); 409 "This branch has employees. Transfer them first." / "هذا الفرع فيه موظفون. انقلهم أولًا." with the `GetLocationImpact` object in `data` (deactivating). Before deactivating, show `GetLocationImpact`
- Status: Ready on `feature/hr-p3`

### GetLocationImpact
- Verb / Route: `GET api/Org/GetLocationImpact?id={id}`
- Permission: token only (any signed-in user)
- Request: `id` (int, query, required)
- Response data: the impact object with `employees` (its employees, see "Employee counts"); blocker `Employees` while it has employees, step "Transfer its employees (1) to another branch." / "انقل موظفيه (1) إلى فرع آخر."; `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.id`; 401; 404 when the branch does not exist
- Status: Ready on `feature/hr-p3`

```json
{ "employees": 1, "canDeactivate": false,
  "blockers": [{ "type": "Employees", "count": 1, "step": "Transfer its employees (1) to another branch." }] }
```

## Employees

Employee files. P3-A2 creates them: screen ش03 "إنشاء موظف", a form in four steps (the person, the job data, the first contract, the review). P3-A3 adds the directory (ش02), the org chart (ش12), and the typed employee picker. P3-A4 adds the employee file (ش04): the header and overview, its sections by permission, the edit of each section by HR, the photo, and the employee's own data export. P3-A5 adds the job history (`GetHistory`); the job changes themselves are under Job changes. Phase 3: when the installation switches off `Features.Employees`, every `Employees` endpoint answers 404.

**One file per person:** an account has at most one file. Before step 2, call `CheckPerson` with the chosen account or the typed work email: when it returns `employee`, show "لهذا الشخص ملف موظف بالفعل" with a link to that file instead of continuing (scenario 1); when it returns only `account` for a typed email, offer to link that account. `CreateEmployee` refuses the same cases with a 409 whose `data` says what exists.

**The lists of the form:** companies, branches, sectors, departments, positions, grades, and cost centers come from the `Org` endpoints with `companyId` (company and branch first, then the sector, department, and position of that company: `Org/GetDepartments?companyId=&sectorId=`, `Org/GetPositions?departmentId=`). Employment types and contract types come from `Lookups/GetLookups?category=EmploymentType` and `category=ContractType` (with `country` = the branch's country). The line manager and the account are chosen by typing (`GetManagerPicker`, `GetAccountPicker`). `GetCreateOptions` gives the rules of the form.

**Suggestions:** the grade is the position's (`Org/GetPositions` gives `gradeId`) and the cost center the department's (`Org/GetDepartments` gives `costCenterId`); send them empty to take these. The probation end is the hire date plus the branch country's `Hiring.ProbationDays` (90 days to start in both countries) when it is sent empty, unless the start status is `Active`. The position's suggested role (`suggestedRoleId` in `Org/GetPositions`) is shown, and given to the account only when the user ticks it (`grantSuggestedRole`, needs `HrUsers.Manage`: show the box when `canGrantRoles` is `true`).

**Required fields:** always required: the person (an account, or the user name, work email, both names, and the first password of a new account), `companyId`, `locationId`, `departmentId`, `positionId`, `hireDate`, `startStatus`. The system setting `Hiring.RequiredFields` adds any of `Phone`, `LineManager` (a line manager, or `noManagerReason` for the top of the structure), `EmploymentType`, `CostCenter` (after the department's is taken), `FirstContract`; `LineManager` and `EmploymentType` to start. Mark them from `GetCreateOptions.requiredFields`.

**Salary:** the form has no salary fields yet: the package is added from the payroll screens (P10-A2). For a user without `HrPackage.View`, show "حزمة الأجر مخفية لدورك" as in the prototype.

### GetCreateOptions
- Verb / Route: `GET api/Employees/GetCreateOptions`
- Permission: `HrEmployee.Add`
- Request: -
- Response data: `startStatuses` (`Onboarding`, `Probation`, `Active`), `requiredFields` (array, see Required fields), `allowDrafts` (bool, `Hiring.AllowDrafts`: hide "حفظ كمسودة" when `false`), `codePattern` (such as `EMP-{0000}`: show the code field disabled with this pattern; the code is given on save), `headcountOverflow` (`Warn` or `Block`), `probationDays` (array of `country`, `days`: the default probation per country), `canGrantRoles` (bool); `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 401; 403
- Status: Ready on `feature/hr-p3`

```json
{ "startStatuses": ["Onboarding", "Probation", "Active"], "requiredFields": ["LineManager", "EmploymentType"], "allowDrafts": true,
  "codePattern": "EMP-{0000}", "headcountOverflow": "Warn",
  "probationDays": [{ "country": "EG", "days": 90 }, { "country": "SA", "days": 90 }], "canGrantRoles": false }
```

### GetAccountPicker
- Verb / Route: `POST api/Employees/GetAccountPicker`
- Permission: `HrEmployee.Add` (no permission on the users screen is needed)
- Request: `search` (string, required, up to 100: part of a name, the user name, or the email; the Arabic spelling is ignored as in `Users/GetUsers`: "احمد" finds "أحمد", "مني" finds "منى")
- Response data: up to 20 active accounts by Arabic name: `id`, `userName`, `email`, `nameAr`, `nameEn`, `isActive`, `employeeId` and `employeeCode` (set when the account already has a file: show it as "مرتبط بملف موظف" and do not let it continue); `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.search` "This field is required." / "هذا الحقل مطلوب."; 401; 403
- Status: Ready on `feature/hr-p3`

### GetManagerPicker
- Verb / Route: `POST api/Employees/GetManagerPicker`
- Permission: `HrEmployee.Add`
- Request: `search` (string, required, up to 100: part of a name, with the same Arabic spelling rule, or of the code), `companyId` (int, optional: those working for that company)
- Response data: up to 20 employees counted today (see "Employee counts" under Organization), by Arabic name: `id` (the value of `managerEmployeeId`), `code`, `nameAr`, `nameEn`, `positionNameAr`, `positionNameEn`, `departmentNameAr`, `departmentNameEn`; `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.search`; 400 `errors.companyId` "The value of this field is not valid." / "قيمة هذا الحقل غير صحيحة." for `0`; 401; 403
- Status: Ready on `feature/hr-p3`

### CheckPerson
- Verb / Route: `POST api/Employees/CheckPerson`
- Permission: `HrEmployee.Add`
- Request: one of `userId` (string: the account chosen to link) or `email` (string: the work email typed for a new account; letter case ignored)
- Response data: `account` (the account object of `GetAccountPicker`, or `null` when no account has the email), `employee` (its file, or `null`: `id`, `code`, `nameAr`, `nameEn`, `serviceStatus`); `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.userId` "This field is required." / "هذا الحقل مطلوب." (neither sent); 400 `errors.email` "Send the account or the email, not both." / "أرسل الحساب أو البريد، وليس الاثنين." (both sent) or "The email is not valid." / "البريد الإلكتروني غير صحيح."; 401; 403; 404 for an unknown `userId`
- Status: Ready on `feature/hr-p3`

```json
{ "account": { "id": "8c1f...", "userName": "mona", "email": "mona@company.com", "nameAr": "منى علي", "nameEn": "Mona Ali", "isActive": true,
               "employeeId": 15, "employeeCode": "EMP-0015" },
  "employee": { "id": 15, "code": "EMP-0015", "nameAr": "منى علي", "nameEn": "Mona Ali", "serviceStatus": "Active" } }
```

### CreateEmployee
- Verb / Route: `POST api/Employees/CreateEmployee` (multipart form, for the contract file)
- Permission: `HrEmployee.Add`
- Request:
  - `requestId` (guid, required): made once when the form opens and sent again on every retry of the same form. A save that comes again with the same `requestId` returns the employee already made, with 200, and creates nothing.
  - `draftId` (int, optional): the draft the form came from; it is removed with the save.
  - Person, one of: `userId` (an active account without a file; its names become the employee's), or a new account: `userName`, `email` (the work email: the employee logs in with either), `nameAr`, `nameEn`, `password` (the first password; the rules and the messages of `Users/AddUser`). `phone` (optional, up to 30).
  - Job: `companyId`, `locationId` (a branch of the company: its country gives the employee's country rules), `departmentId` (of the company), `positionId` (of the department), `gradeId` and `costCenterId` (optional: see Suggestions), `managerEmployeeId` (optional: an employee in service), `noManagerReason` (up to 500: why there is no line manager), `employmentTypeId`, `hireDate` (`yyyy-MM-dd`), `probationEndDate` (optional, after `hireDate`), `startStatus` (`Onboarding`, `Probation`, or `Active`), `grantSuggestedRole` (bool, default `false`).
  - First contract (optional): `contractTypeId` (a `ContractType` value), `contractEndDate` (required for `ContractType.FixedTerm`, not allowed for `ContractType.Indefinite`, after `hireDate`), `noticeDays` (0 to 365), `weeklyHours` (1 to 168), `contractFile` (a document: PDF, Word, Excel, or a scan, as in the other uploads). The contract starts on the hire date and is saved signed (`Active`, version 1; see Contracts).
- The save is one transaction: the code (from `General.EmployeeCodePattern`), the file, the hire job record, the first service status, the first contract and its file, and the account (a new one with the `Employee` role, or the linked one, which gets the `Employee` role when it lacks it, and the suggested role when asked; a linked account that gets a role has its sessions ended, as on the users screen, so it logs in again). A refused save leaves nothing.
- Over the position's approved headcount (its holders plus the new employee): `Org.HeadcountOverflow` `Warn` saves and says so in the message, `Block` refuses.
- Response data: the saved employee, for the result page: `employeeId` (also in `outId`), `code`, `nameAr`, `nameEn`, `userId`, `userName`, `serviceStatus`, `hireDate`, `probationEndDate`, `company`, `sector`, `department`, `position`, `grade`, `costCenter`, `manager`, `employmentType` (each `id`, `code` (null for a position and an employment type), `nameAr`, `nameEn`; the last four `null` when empty), `location` (with `city` and `country`), `noManagerReason`, `contract` (`id`, `contractType`, `startDate`, `endDate`, `noticeDays`, `weeklyHours`, `fileName` (for `Files/SignUrls`), `fileOriginalName`; `null` without a contract), `suggestedRole` (`id`, `nameAr`, `nameEn`, `granted`; `null` when the position suggests none), `hasOnboardingChecklist` (an onboarding checklist was made: start status `Onboarding` or `Probation`; see Onboarding), `nextActions` (in order: `CompleteFile`, `AddContract` (no contract), `FollowOnboarding` (with a checklist), `GrantSuggestedRole` (a suggested role the account lacks): the buttons "استكمال الملف", "إضافة عقد", "متابعة التجهيز"); `message` "The employee file was created." / "تم إنشاء ملف الموظف.", or "The employee file was created. The position now has more holders than its approved headcount." / "تم إنشاء ملف الموظف. أصبح عدد شاغلي الوظيفة أكبر من العدد المعتمد." (saved over the headcount with `Warn`: show it as a warning)
- Errors:
  - 400 "This field is required." on each required field (see Required fields), on `requestId` when empty, and on `contractTypeId` when other contract fields or a file are sent without it; 400 "The value of this field is not valid." / "قيمة هذا الحقل غير صحيحة." on an id of `0` or a value that is not a number or a date.
  - 400 on the choices, all at once: `errors.companyId` "Choose an active company." / "اختر شركة نشطة."; `errors.locationId` "Choose an active branch." / "اختر فرعًا نشطًا." or "Choose a branch of the chosen company." / "اختر فرعًا من الشركة المختارة."; `errors.departmentId` "Choose an active department." / "اختر إدارة نشطة." or "Choose a department of the chosen company." / "اختر إدارة من الشركة المختارة."; `errors.positionId` "Choose an active position." / "اختر وظيفة نشطة." or "Choose a position of the chosen department." / "اختر وظيفة من الإدارة المختارة."; `errors.gradeId` "Choose an active grade." / "اختر درجة نشطة."; `errors.costCenterId` "Choose an active cost center." / "اختر مركز تكلفة نشطًا." or "Choose a cost center of the chosen company." / "اختر مركز تكلفة من الشركة المختارة."; `errors.managerEmployeeId` "Choose a line manager in service, other than the employee." / "اختر مديرًا مباشرًا في الخدمة غير الموظف نفسه.".
  - 400 `errors.employmentTypeId` "Choose an available employment type." / "اختر نوع توظيف متاحًا."; `errors.contractTypeId` "Choose an available contract type." / "اختر نوع عقد متاحًا."; `errors.contractEndDate` "A fixed-term contract needs an end date." / "العقد محدد المدة يحتاج تاريخ نهاية.", "An indefinite contract has no end date." / "العقد غير محدد المدة ليس له تاريخ نهاية.", or "The contract must end after the hire date." / "يجب أن تكون نهاية العقد بعد تاريخ التعيين."; `errors.probationEndDate` "The probation must end after the hire date." / "يجب أن تكون نهاية التجربة بعد تاريخ التعيين."; `errors.startStatus` "The start status is Onboarding, Probation, or Active only." / "حالة بداية الخدمة: تهيئة أو تحت التجربة أو نشط فقط."; `errors.userId` "Choose an active account." / "اختر حسابًا مفعّلًا."; `errors.grantSuggestedRole` "This position has no suggested role." / "هذه الوظيفة ليس لها دور مقترح."; `errors.contractFile` with the reason of a refused file; the account fields as in `Users/AddUser`.
  - 401; 403 without `HrEmployee.Add`, when `grantSuggestedRole` is `true` without `HrUsers.Manage`, when the suggested role is the System Admin role and the user is not a System Admin, and when linking a System Admin account by a user who is not one.
  - 409 "This person already has an employee file. Open the existing file instead of creating a second one." / "لهذا الشخص ملف موظف بالفعل. افتح الملف الموجود بدل إنشاء ملف ثانٍ." with `data` = the existing file (`id`, `code`, `nameAr`, `nameEn`, `serviceStatus`): the account, or the account of the typed email, has a file (scenario 1).
  - 409 "This email belongs to an existing account. Link the employee to that account instead of creating a new one." / "هذا البريد لحساب موجود. اربط الموظف بهذا الحساب بدل إنشاء حساب جديد." with `data` = the account (as in `GetAccountPicker`).
  - 409 "This user name is already used." / "اسم المستخدم مستخدم من قبل."; 409 "This position would have more holders than its approved headcount." / "سيصبح عدد شاغلي الوظيفة أكبر من العدد المعتمد لها." (`Block`); 409 "The record was changed by someone else. Reload it and try again." / "تم تعديل السجل من مستخدم آخر. أعد تحميله وحاول مرة أخرى." (the account was linked to a file by someone else at the same moment).
- Status: Ready on `feature/hr-p3`

```json
{ "employeeId": 47, "code": "EMP-0047", "nameAr": "ياسمين حمدي", "nameEn": "Yasmin Hamdy", "userId": "4f13...", "userName": "yasmin",
  "serviceStatus": "Probation", "hireDate": "2026-12-15", "probationEndDate": "2027-03-15",
  "company": { "id": 2, "code": "ELITE", "nameAr": "شركة النخبة", "nameEn": "Elite Tech" },
  "location": { "id": 1, "code": null, "nameAr": "فرع القاهرة", "nameEn": "Cairo", "city": "القاهرة", "country": "EG" },
  "sector": { "id": 1, "code": "TECH", "nameAr": "التقنية", "nameEn": "Tech" },
  "department": { "id": 3, "code": "DEV", "nameAr": "البرمجة", "nameEn": "Development" },
  "position": { "id": 5, "code": null, "nameAr": "مطور", "nameEn": "Developer" },
  "grade": { "id": 2, "code": "G2", "nameAr": "الدرجة الثانية", "nameEn": "Grade 2" },
  "manager": { "id": 12, "code": "EMP-0012", "nameAr": "أحمد سامي", "nameEn": "Ahmed Samy" }, "noManagerReason": null,
  "employmentType": { "id": 41, "code": null, "nameAr": "دوام كامل", "nameEn": "Full time" },
  "costCenter": { "id": 1, "code": "CC-DEV", "nameAr": "مركز البرمجة", "nameEn": "Development center" },
  "contract": { "id": 9, "contractType": { "id": 44, "code": null, "nameAr": "محدد المدة", "nameEn": "Fixed term" },
                "startDate": "2026-12-15", "endDate": "2027-12-14", "noticeDays": 30, "weeklyHours": 40,
                "fileName": "c1d2e3....pdf", "fileOriginalName": "contract.pdf" },
  "suggestedRole": null, "hasOnboardingChecklist": true, "nextActions": ["CompleteFile", "FollowOnboarding"] }
```

**Contract files:** a contract file opens (`Files/SignUrls`) for a holder of `HrContract.List` or `HrContract.Manage` who sees the employee, and for a System Admin.

**Drafts:** "حفظ كمسودة" keeps an incomplete form while `Hiring.AllowDrafts` is on (the start value). A draft is not an employee: it has no code, no account, and appears in no list or count but `GetDrafts`. Everyone with `HrEmployee.Add` sees every draft. The password and the contract file are not kept: they are entered again before the save.

### GetDrafts
- Verb / Route: `GET api/Employees/GetDrafts`
- Permission: `HrEmployee.Add`
- Request: -
- Response data: the drafts, last saved first: `id`, `nameAr`, `nameEn` (the form's, or the linked account's; `null` when not typed yet), `savedBy` (user name), `savedAt` (UTC, without an offset); `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 401; 403
- Status: Ready on `feature/hr-p3`

### GetDraft
- Verb / Route: `GET api/Employees/GetDraft?id={id}`
- Permission: `HrEmployee.Add`
- Request: `id` (int, query, required)
- Response data: the fields of `GetDrafts` and `data`: the form as saved (the fields of `CreateEmployee` without `requestId`, `draftId`, `password`, and `contractFile`; empty ones `null`); `message` "Request completed successfully." / "تمت العملية بنجاح."
- Errors: 400 `errors.id`; 401; 403; 404
- Status: Ready on `feature/hr-p3`

### SaveDraft
- Verb / Route: `POST api/Employees/SaveDraft`
- Permission: `HrEmployee.Add`
- Request: `id` (int, optional: the draft to save again; leave it out for a new one), `data` (object, required: any of the form fields, as in `GetDraft`). Nothing is required; lengths, ids, the start status, and dates after the hire date are checked as in `CreateEmployee` (errors named `data.{field}`)
- Response data: `null`; the draft's id in `outId` (send it as `id` on the next save and as `draftId` on `CreateEmployee`); `message` "The draft was saved." / "تم حفظ المسودة."
- Errors: 400 `errors["data.{field}"]`; 401; 403; 404 for an unknown `id`; 409 "Saving drafts is switched off in the settings." / "حفظ المسودات غير مسموح في الإعدادات."
- Status: Ready on `feature/hr-p3`

### DeleteDraft
- Verb / Route: `POST api/Employees/DeleteDraft`
- Permission: `HrEmployee.Delete`
- Request: `id` (int, required)
- Response data: `null`; `message` "The draft was deleted." / "تم حذف المسودة."
- Errors: 400 `errors.id`; 401; 403; 404
- Status: Ready on `feature/hr-p3`

### GetEmployees
- Verb / Route: `POST api/Employees/GetEmployees` (screen ش02 "دليل الموظفين", tab "الدليل")
- Permission: a signed-in user who holds `HrEmployee.List` or `HrEmployee.ViewAll` (HR), or who has people under them by relationship (a line manager, a department head, a sector head). Anyone else: 403 (hide the menu item for them). The rows are always limited to the user's scope (plan section 4.3)
- Request: `pageNumber`, `pageSize` (1 to 100, default 10), `sortBy` (`code` the default, `nameAr`, `nameEn`, `hireDate`, `serviceStatus`), `sortType` (`asc`, `desc`); filters, all optional and combined: `search` (up to 100: part of a name with the Arabic spelling rule, "احمد" finds "أحمد", or of the code), `companyId` (the header's company choice), `sectorId`, `departmentId` (that department only), `positionId`, `managerEmployeeId`, `locationId`, `employmentTypeId`, `serviceStatus` (`Onboarding`, `Probation`, `Active`, `Suspended`, `Resigned`, `Terminated`)
- Without `serviceStatus` the list holds employees in service (Onboarding, Probation, Active, Suspended). `Resigned` and `Terminated` list only for HR (`HrEmployee.List`, `HrEmployee.ViewAll`); for a manager they give an empty list. No match is an empty list with `totalCount` 0, never an error
- Response data: the page of rows; `totalCount` = all matching rows. Each row: `id`, `code`, `nameAr`, `nameEn`, `company` (`id`, `code`, `nameAr`, `nameEn`), `location` (`id`, `nameAr`, `nameEn`, `city`, `country`: show "القاهرة · مصر"), `sector`, `department` (`id`, `code`, `nameAr`, `nameEn`), `position` (`id`, `nameAr`, `nameEn`), `manager` (`id`, `code`, `nameAr`, `nameEn`, or `null`), `employmentType` (`id`, `nameAr`, `nameEn`, or `null`), `hireDate`, `serviceStatus`, `availability` (array of the daily badges `OnLeave`, `Offboarding`; empty until leave and offboarding exist, P5 and P6), `photoFileName` (the stored name for `Files/SignUrls`, or `null`). The job data is the record of today: the last one for an employee whose service ended, the first one for a hire still ahead. Identity, bank, and pay are never in the list
- Errors: 400 `errors.<field>` "The value of this field is not valid." / "قيمة هذا الحقل غير صحيحة." (a page size above 100, an id of `0`, an unknown `serviceStatus` or `sortBy`); 401; 403
- Status: Ready on `feature/hr-p3`

```json
{ "isDone": true, "message": "Request completed successfully.", "totalCount": 37, "data": [
  { "id": 15, "code": "EMP-0015", "nameAr": "منى علي", "nameEn": "Mona Ali",
    "company": { "id": 2, "code": "ELITE", "nameAr": "شركة النخبة", "nameEn": "Elite Tech" },
    "location": { "id": 3, "nameAr": "فرع الرياض", "nameEn": "Riyadh", "city": "الرياض", "country": "SA" },
    "sector": { "id": 2, "code": "TECH", "nameAr": "التقنية", "nameEn": "Technology" },
    "department": { "id": 3, "code": "D-220", "nameAr": "التصميم", "nameEn": "Design" },
    "position": { "id": 7, "nameAr": "مصمم واجهات", "nameEn": "UI Designer" },
    "manager": { "id": 3, "code": "EMP-0003", "nameAr": "سارة محمود", "nameEn": "Sara Mahmoud" },
    "employmentType": { "id": 41, "nameAr": "دوام كامل", "nameEn": "Full time" },
    "hireDate": "2024-07-01", "serviceStatus": "Active", "availability": [], "photoFileName": null } ] }
```

### GetOrgChart
- Verb / Route: `POST api/Employees/GetOrgChart` (screen ش12 "الهيكل التنظيمي": tabs "الهيكل" and "عرض قائمة")
- Permission: a signed-in user. The structure (companies, branches, sectors, departments, heads, counts, vacancies) is shown to everyone; the employees on the cards are only those in the user's scope (an employee sees only themself, a line manager their team)
- Request: `companyId` (optional: the header's company choice), `sectorId` (optional: "القطاع أو الإدارة"), `search` (optional, up to 100: "بحث باسم موظف", the same rule as `GetEmployees`; the structure stays and only matching employees are listed), `includeInactive` (bool, default `false`: inactive companies, sectors, and departments)
- Response data: `currency` (the system currency, for "سيستم واحد · عملة واحدة"), `companies` (each: `id`, `code`, `name`, `branches` (`id`, `name`, `city`, `country`: "الفروع: القاهرة (مصر)، الرياض (السعودية)"), `sectors` (each: `id`, `code`, `name`, `headName` ("مدير القطاع"), `isActive`, `departments` in tree order: `id`, `code`, `name`, `parentId`, `level` (0 under the sector, 1 below it, ...), `headName` ("رئيس الإدارة"), `employeeCount` (everyone in service, as on the organization screens), `vacantCount` (open places of its active positions), `isActive`, `employees` (in scope, by name: `id`, `code`, `name`, `positionName`, `availability`), `vacancies` (the positions with open places: `positionId`, `positionName`, `vacantCount`; a position whose holders fill its approved headcount is not listed)))), `list` (the "عرض قائمة" rows, one per department: `departmentId`, `companyName`, `sectorName`, `departmentName`, `parentDepartmentName`, `headName`, `employeeCount`). Names are in the request language (the other name when it is empty). Cards carry no identity, bank, or pay data
- Errors: 400 `errors.companyId` or `errors.sectorId` for `0`; 401
- Status: Ready on `feature/hr-p3`

```json
{ "currency": "USD", "companies": [ { "id": 2, "code": "ELITE", "name": "شركة النخبة",
    "branches": [ { "id": 1, "name": "فرع القاهرة", "city": "القاهرة", "country": "EG" } ],
    "sectors": [ { "id": 2, "code": "TECH", "name": "التقنية", "headName": "طارق نبيل", "isActive": true, "departments": [
      { "id": 4, "code": "D-210", "name": "البرمجة", "parentId": null, "level": 0, "headName": "كريم حسن", "employeeCount": 6, "vacantCount": 2, "isActive": true,
        "employees": [ { "id": 12, "code": "EMP-0012", "name": "أحمد سامي", "positionName": "مطور واجهات", "availability": [] } ],
        "vacancies": [ { "positionId": 9, "positionName": "مطور خلفية", "vacantCount": 2 } ] } ] } ] } ],
  "list": [ { "departmentId": 4, "companyName": "شركة النخبة", "sectorName": "التقنية", "departmentName": "البرمجة",
              "parentDepartmentName": null, "headName": "كريم حسن", "employeeCount": 6 } ] }
```

### GetEmployeePicker
- Verb / Route: `POST api/Employees/GetEmployeePicker`
- What it is: the one typed search behind every field that chooses an employee (plan section 2.11). Call it as the user types; an empty `search` gives the first page
- Request: `purpose` (required, see the table), `search` (optional, up to 100: part of a name with the Arabic spelling rule, or of the code), `companyId` (optional: employees working for that company), `employeeId` (optional, `Manager` only: the employee being edited; they and everyone under them in the reporting chain are left out), `locationId` (optional, `DeviceUser` only: the device's branch)
- Response data: up to 20 employees by Arabic name: `id`, `code`, `nameAr`, `nameEn`, `department` (`id`, `code`, `nameAr`, `nameEn`), `location` (`id`, `nameAr`, `nameEn`, `city`, `country`), `serviceStatus` (show it for the record purposes, where an employee whose service ended can be chosen)
- Who is returned: always within the user's scope. The colleague purposes also give the employees in service of the user's own company (never the user); a user without a file gets their scope only
- Errors: 400 `errors.purpose` "The value of this field is not valid." / "قيمة هذا الحقل غير صحيحة." (missing or unknown); 400 for an id of `0` or a search above 100; 401; 403 without the purpose's permission
- Status: Ready on `feature/hr-p3`

| `purpose` | Field | Returns | Permission (any) |
|---|---|---|---|
| `Manager` | Line manager (create, edit, job change) | In service | `HrEmployee.Add`, `HrEmployee.Edit`, `HrEmployee.JobChange` |
| `DepartmentHead`, `SectorHead` | Head of a department or sector (send `companyId`) | In service | `HrOrg.Manage` |
| `JobChange` | The employee of a job change | In service | `HrEmployee.JobChange` |
| `Asset` | The employee receiving an asset | In service | `HrAsset.Manage` |
| `LeaveDelegate`, `ApprovalDelegation`, `TaskReassignment` | Leave delegate, approval delegate, task's new owner | In service, scope plus colleagues of the user's company | Signed-in user |
| `Handover` | Handover receiver | In service | `HrOffboarding.Manage` |
| `NamedApprover` | A named approver in a workflow step | In service | `HrWorkflow.Manage` |
| `Package` | The employee of a salary package | In service | `HrPackage.Manage` |
| `DeviceUser` | The employee of a device user number (send the device's `locationId`) | In service | `HrAttendance.Manage` |
| `Letter`, `Document`, `LeaveBalance` | Letters, documents, leave balances | Any status, with `serviceStatus` | `HrLetter.Issue`; `HrDocument.List` or `HrDocument.Manage`; `HrLeave.ViewAll`, `HrLeave.Manage`, or `HrLeave.AdjustBalance` |
| `Rehire` | The employee to rehire | Only those whose service ended (`Resigned`, `Terminated`) | `HrEmployee.JobChange` |

"In service" means Onboarding, Probation, Active, or Suspended with a job record in force today (BR-05: a terminated employee is never chosen for new work). `GetManagerPicker` of the create form stays as it is; new screens use `GetEmployeePicker`.

### GetEmployeeById
- Verb / Route: `GET api/Employees/GetEmployeeById?id=` (screen ش04 "ملف الموظف": the header, the overview, and the tabs to show)
- Permission: a signed-in user who sees the employee (plan section 4.3: the employee themself, their managers by relationship, HR by scope). Outside the scope: 404
- Request: `id` (the employee id, required)
- Response data: `id`, `code`, `nameAr`, `nameEn`, `serviceStatus`, `availability` (as in `GetEmployees`), `photoFileName` (the stored name to pass to `Files/SignUrls`, or `null` without a photo), `job` (the "بيانات الوظيفة" card, the record of today: `company`, `sector`, `department`, `grade`, `costCenter`, `manager` (`id`, `code`, `nameAr`, `nameEn`; `costCenter` and `manager` `null` when empty), `position`, `employmentType` (`id`, `nameAr`, `nameEn`; `employmentType` `null` when empty), `location` (`id`, `nameAr`, `nameEn`, `city`, `country`), `hireDate`, `probationEndDate`, `effectiveFrom` (the start of the record shown), `noManagerReason` (the top of the structure)), `requiredActions` (the "إجراءات مطلوبة" box: `key`, `date` (or `null`)), `openAssets` (the assets the employee holds now, for everyone who opens the file: `assignmentId`, `assetType` (`id`, `nameAr`, `nameEn`), `description`, `serialNumber`, `handedOn`; see Assets), `sections` (the tabs this user may open, in order: `key`, `canEdit`)
- `requiredActions` keys, each given only to whom it concerns: `MissingIdentityDocument` (no identity document), `IdentityDocumentExpiring` / `IdentityDocumentExpired` (the latest document of a type, with its expiry date; an older one replaced by a newer is history) and `MissingBankAccount`: for who sees the identity or bank group; `ContractEnding` (the standing contract, signed with no signed renewal or amendment after it, ends within `Alerts.ContractExpiryDays`): for the employee and holders of `HrContract.List` or `HrContract.Manage`; `ProbationEnding` (the probation ends within `Alerts.ProbationEndDays`): for everyone who opens the file. Onboarding and offboarding actions come with those parts
- `sections` keys: `Personal`, `Identity`, `Contact` (with the emergency contacts), `Dependents`, `Education` (with the experience), `Bank`. `Personal`, `Contact`, `Dependents`, `Education`: the employee and HR (`HrEmployee.List`, `HrEmployee.ViewAll`, or `HrEmployee.Edit`). `Identity`: the employee and `HrEmployee.ViewSensitive`. `Bank`: the employee, `HrEmployee.ViewSensitive`, and `HrPayroll.View`. A manager by relationship gets the overview and the job only (`sections` empty). `canEdit`: `HrEmployee.Edit` on a section the user may read, never on their own file (the employee asks through a data change request, P4-A2). The job data is not a section: it changes only through a job change (P3-A5). The tabs of later parts (contracts, documents, assets, attendance and leave, performance) are added by those parts
- Errors: 400 `errors.id` "The value of this field is not valid." for `0`; 401; 404 (outside the scope or unknown)
- Status: Ready on `feature/hr-p3`

```json
{ "id": 12, "code": "EMP-0012", "nameAr": "أحمد سامي", "nameEn": "Ahmed Samy", "serviceStatus": "Active", "availability": [],
  "photoFileName": "9b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e.png",
  "job": { "company": { "id": 2, "code": "ELITE", "nameAr": "شركة النخبة", "nameEn": "Elite Tech" },
    "sector": { "id": 2, "code": "TECH", "nameAr": "التقنية", "nameEn": "Technology" },
    "department": { "id": 4, "code": "DEV", "nameAr": "البرمجة", "nameEn": "Development" },
    "position": { "id": 9, "code": null, "nameAr": "مطور", "nameEn": "Developer" },
    "grade": { "id": 2, "code": "G2", "nameAr": "درجة 2", "nameEn": "Grade 2" },
    "employmentType": { "id": 41, "code": null, "nameAr": "دوام كامل", "nameEn": "Full time" },
    "manager": { "id": 3, "code": "EMP-0003", "nameAr": "طارق نبيل", "nameEn": "Tarek Nabil" }, "costCenter": null,
    "location": { "id": 1, "nameAr": "فرع القاهرة", "nameEn": "Cairo", "city": "القاهرة", "country": "EG" },
    "hireDate": "2024-07-01", "probationEndDate": null, "effectiveFrom": "2024-07-01", "noManagerReason": null },
  "requiredActions": [ { "key": "IdentityDocumentExpiring", "date": "2026-12-26" }, { "key": "MissingBankAccount", "date": null } ],
  "sections": [ { "key": "Personal", "canEdit": true }, { "key": "Identity", "canEdit": true }, { "key": "Contact", "canEdit": true },
    { "key": "Dependents", "canEdit": true }, { "key": "Education", "canEdit": true }, { "key": "Bank", "canEdit": true } ] }
```

### GetSection
- Verb / Route: `GET api/Employees/GetSection?employeeId=&section=` (one tab of ش04)
- Permission: as `GetEmployeeById`; a section the user may not read (not in `sections`): 403. Each view of `Identity` or `Bank` is logged (who, when, which employee)
- Request: `employeeId` (required), `section` (required: `Personal`, `Identity`, `Contact`, `Dependents`, `Education`, `Bank`)
- Response data: `section`, and only the property of that section (the others `null`):
  - `personal`: `nameAr`, `nameEn`, `gender`, `nationality`, `maritalStatus`, `religion` (`id`, `nameAr`, `nameEn`, or `null`), `birthDate`
  - `identityDocuments` (array, the newest first in each type, an expired one kept as history): `id`, `documentType` (`id`, `nameAr`, `nameEn`), `number` (masked: only the last four characters show, as "••••••••••4567"), `issueDate`, `expiryDate`, `status` (`Valid`, `ExpiringSoon` (within `Alerts.DocumentExpiryDays`), `Expired`, `MissingData` (no number or no expiry date))
  - `contact`: `workEmail` (the account's email: shown, not edited here), `workPhone`, `personalEmail`, `personalPhone`, `address`, `emergencyContacts` (the primary first: `id`, `name`, `relationship` (`id`, `nameAr`, `nameEn`), `phone`, `isPrimary`)
  - `dependents` (array): `id`, `name`, `relationship`, `gender` (or `null`), `birthDate`
  - `education`: `education` (newest first: `id`, `educationLevel` (`id`, `nameAr`, `nameEn`), `institution`, `major`, `startDate`, `endDate`), `experience` (newest first: `id`, `companyName`, `jobTitle`, `startDate`, `endDate` (`null` for the current one))
  - `bank`: `bank` (`id`, `nameAr`, `nameEn`), `accountHolderName`, `iban` (masked like the numbers); `null` when there is no account
- Errors: 400 `errors.section` "The value of this field is not valid." / "قيمة هذا الحقل غير صحيحة." (missing or unknown); 401; 403; 404
- Status: Ready on `feature/hr-p3`

```json
{ "section": "Identity", "personal": null, "contact": null, "dependents": null, "education": null, "bank": null,
  "identityDocuments": [
    { "id": 5, "documentType": { "id": 61, "code": null, "nameAr": "بطاقة الرقم القومي", "nameEn": "National ID" }, "number": "••••••••••4567",
      "issueDate": "2020-01-01", "expiryDate": "2029-01-01", "status": "Valid" },
    { "id": 2, "documentType": { "id": 61, "code": null, "nameAr": "بطاقة الرقم القومي", "nameEn": "National ID" }, "number": "••••••••••0000",
      "issueDate": "2010-01-01", "expiryDate": "2019-12-31", "status": "Expired" } ] }
```

### EditSection
- Verb / Route: `POST api/Employees/EditSection` (the "حفظ" of one tab)
- Permission: `HrEmployee.Edit`, on a section the user may read (`canEdit` in `GetEmployeeById`); otherwise 403. Nobody edits their own file: 409 "You cannot change your own file directly. Send a data change request instead." / "لا يمكنك تعديل ملفك مباشرة. أرسل طلب تعديل بيانات بدلًا من ذلك." Every change is in the audit log (identity numbers and the IBAN written as `***`)
- Request: `employeeId`, `section`, and the object of that section (required; the others are ignored). A list replaces the section's list: an item with `id` keeps and updates that row, an item without `id` is added, a row left out is removed. Lookups are the values available for the country of the employee's branch (`Lookups/GetLookups?category=&country=`)
  - `personal`: `nameAr`, `nameEn` (required, as in `CreateEmployee`), `genderId`, `birthDate` (not in the future), `nationalityId`, `maritalStatusId`, `religionId`
  - `identityDocuments` (array): `id` (to correct a saved one), `documentTypeId` (required: `DocumentType.NationalId`, `DocumentType.Passport`, `DocumentType.ResidencePermit`, `DocumentType.WorkPermit`), `number` (up to 50; empty on a saved document keeps its number), `issueDate` (not in the future), `expiryDate` (after the issue date; a past one is saved, with the status `Expired`). Documents are never removed by leaving them out: an old one stays as history. A new document (no `id`) of a type the employee has a current document of replaces it, as renewing on the documents screen does. Number rules follow the country of the branch: the national id and the residence permit are digits of the length set by `Identity.NationalIdLength` and `Identity.ResidencePermitLength` (Egypt 14 and any; Saudi Arabia 10 and 10); with `0`, and for a passport or work permit, 5 to 20 English letters or digits
  - `contact`: `workPhone`, `personalPhone` (up to 30), `personalEmail` (an email), `address` (up to 500), `emergencyContacts` (array, may be empty: `id`, `name`, `relationshipId`, `phone` (required, up to 30), `isPrimary`; exactly one primary when there are any)
  - `dependents` (array): `id`, `name`, `relationshipId` (required), `genderId`, `birthDate` (not in the future)
  - `education`: `education` (array: `id`, `educationLevelId`, `institution` (required, up to 200), `major` (up to 200), `startDate`, `endDate` (after the start)), `experience` (array: `id`, `companyName` (required, up to 200), `jobTitle` (required), `startDate`, `endDate` (after the start, empty for the current one))
  - `bank`: `bankId` (a bank of the branch's country), `accountHolderName` (required), `iban` (spaces and lower case accepted, saved upper case without spaces; checked with the IBAN check digits, 15 to 34 characters; required for the first account, empty keeps the saved one). One account per employee
- Response: `message` "The section was saved." / "تم حفظ القسم."; `outId` = the employee id
- Errors: 400 `errors.<section>` "This field is required." (the section's object missing); 400 `errors.<section>.<field>` with: "The birth date cannot be in the future." / "تاريخ الميلاد لا يمكن أن يكون في المستقبل."; "The issue date cannot be in the future." / "تاريخ الإصدار لا يمكن أن يكون في المستقبل."; "The expiry date must be after the issue date." / "تاريخ الانتهاء يجب أن يكون بعد تاريخ الإصدار."; "The end date must be after the start date." / "تاريخ النهاية يجب أن يكون بعد تاريخ البداية."; "The number must be 14 digits." / "يجب أن يكون عدد خانات الرقم 14." (the country's length); "The number must be 5 to 20 letters or digits." / "الرقم يجب أن يكون من 5 إلى 20 حرفًا أو رقمًا."; "The IBAN is not valid." / "رقم الحساب الدولي (IBAN) غير صحيح."; `errors["contact.emergencyContacts"]` "Mark exactly one emergency contact as the primary one." / "حدد جهة طوارئ واحدة فقط كجهة أساسية."; "The value of this field is not valid." for a lookup not available in the branch's country, a document type that is not an identity document, or an `id` that is not of this file (nothing is saved when any field is refused); 401; 403; 404; 409 (own file)
- Status: Ready on `feature/hr-p3`

```json
{ "employeeId": 12, "section": "Contact",
  "contact": { "workPhone": "0225", "personalEmail": "ahmed@home.example", "personalPhone": "01001234567", "address": "مدينة نصر",
    "emergencyContacts": [ { "id": 7, "name": "سامي علي", "relationshipId": 81, "phone": "01000000001", "isPrimary": true },
                           { "name": "منى سامي", "relationshipId": 87, "phone": "01000000002", "isPrimary": false } ] } }
```

### SetPhoto
- Verb / Route: `POST api/Employees/SetPhoto` (form data; the photo of the file's header)
- Permission: `HrEmployee.Edit` on an employee in scope; not the user's own file (409 as `EditSection`)
- Request: `employeeId`, `photo` (file, required: the Image kind of Files, `.jpg`, `.jpeg`, `.png`, `.webp`, 5 MB by default). A new photo replaces the shown one
- Response: `message` "The photo was saved." / "تم حفظ الصورة."; `outId` = the employee id. The photo shows in `GetEmployeeById` and `GetEmployees` as `photoFileName`, and opens (`Files/SignUrls`) for everyone who sees the employee
- Errors: 400 `errors.photo` "This field is required." or the reason the file was refused (type, size, content, as in Files); 401; 403; 404; 409
- Status: Ready on `feature/hr-p3`

### ExportMyData
- Verb / Route: `GET api/Employees/ExportMyData` (the employee's "تصدير بياناتي", personal data law, SRS NFR-08)
- Permission: a signed-in user with an employee file; only their own data, whatever their roles. A user without a file: 404
- Request: -
- Response data: `exportedAt` (UTC), `file` (as `GetEmployeeById`), `personal`, `identityDocuments`, `contact`, `dependents`, `education`, `bank` (as `GetSection`, with the identity numbers and the IBAN whole). The frontend saves it as a JSON file
- Errors: 401; 404
- Status: Ready on `feature/hr-p3`

### GetHistory
- Verb / Route: `POST api/Employees/GetHistory` (the "وظيفة وتاريخ" tab of ش04)
- Permission: a signed-in user who sees the employee (the employee, their managers by relationship, HR by scope); outside the scope 404. Pay is not in it (pay changes come with P10-A2)
- Request: `employeeId` (required), `types` (optional array of `Hire`, `Transfer`, `Promotion`, `PayChange`, `Rehire`, `Suspend`, `Resume`; empty for all), `from`, `to` (optional effective dates, both included)
- Response data: the steps newest first: `id` (the record, or for a waiting change the change id to pass to `JobChanges/Cancel`), `status` (`Applied` or `Scheduled`: show "مجدول"), `type`, `effectiveFrom`, `effectiveTo` (`null` while in force; a later change closes it the day before), `reason`, `overrideReason` (why a backdated or same-day change was confirmed), `byNameAr`, `byNameEn` (who saved it; `null` for the system), `at` (when it was saved, UTC), `changes` (what changed from the step before; the hire lists the first job): `field` (`Company`, `Location`, `Department`, `Position`, `Grade`, `Manager`, `CostCenter`, `EmploymentType`: `before` and `after` as `id`, `code`, `nameAr`, `nameEn`, `null` when empty; `NoManagerReason`, `ServiceStatus`: `beforeText` and `afterText`). A step is never changed or removed: a correction is a new step
- Errors: 400 `errors.types[0]` "The value of this field is not valid." (an unknown type), `errors.to` (before `from`); 401; 404
- Status: Ready on `feature/hr-p3`

```json
[ { "id": 31, "status": "Scheduled", "type": "Transfer", "effectiveFrom": "2027-01-01", "effectiveTo": null, "reason": "احتياج فريق الواجهات",
    "overrideReason": null, "byNameAr": "سارة كمال", "byNameEn": "Sara Kamal", "at": "2026-12-16T10:20:00Z",
    "changes": [ { "field": "Location", "before": { "id": 1, "code": null, "nameAr": "فرع القاهرة", "nameEn": "Cairo" },
                   "after": { "id": 3, "code": null, "nameAr": "فرع الرياض", "nameEn": "Riyadh" }, "beforeText": null, "afterText": null } ] },
  { "id": 12, "status": "Applied", "type": "Hire", "effectiveFrom": "2024-07-01", "effectiveTo": null, "reason": null, "overrideReason": null,
    "byNameAr": "مدير النظام", "byNameEn": "System Admin", "at": "2024-06-20T08:00:00Z", "changes": [] } ]
```

## Job changes

Screen ش05 "نقل وترقية وتعديل أجر": transfer, promotion, rehire, and suspend or resume, each a new step of the job history with an effective date (P3-A5). Pay change is added in P10-A2. The user picks the employee (`Employees/GetEmployeePicker` with purpose `JobChange`, or `Rehire` for a rehire), the type, the date, and the reason, sees the before and after (`Preview`), then saves (`Save`). Phase 3: when the installation switches off `Features.Employees`, these endpoints answer 404.

**Dates:** a change dated today or before is added to the history at once. A later one is saved as scheduled: the file keeps today's data, the history shows it as "مجدول", and the daily job (`Employees.ApplyScheduledJobChanges`, every day at 00:05 UTC) applies it on its date; it can be cancelled until then. A change never takes effect before the employee's latest step (409, never overridden). A backdated change, or a second change on the same day as another step or a scheduled change, is saved only when the user confirms it with `overrideReason`: `Preview` says so in `needsConfirmation`, and `Save` without it answers 409.

**Approval:** saving needs `HrEmployee.JobChange`. Sending a job change for approval (`SubmitForApproval`) comes with the workflow engine (P4-A1), together with the choice of what happens to the requests waiting at the old line manager (they stay or move); requests exist from P4.

**Fields by type** (an empty field keeps the current value; a field the type does not change is refused):

| `type` | Fields it may change | Status |
|---|---|---|
| `Transfer` | `companyId`, `locationId`, `departmentId`, `positionId`, `gradeId`, `costCenterId`, `employmentTypeId`, `managerEmployeeId` or `noManagerReason` | Employee in service; status kept |
| `Promotion` | `positionId` (of the same department), `gradeId` | Employee in service; status kept |
| `Rehire` | as `Transfer`, plus `startStatus` (required: `Onboarding`, `Probation`, `Active`) and `probationEndDate` | Only `Resigned` or `Terminated`; a new service period: the hire date becomes the effective date, the probation ends on `probationEndDate` or after the branch country's `Hiring.ProbationDays` (not for `Active`), and a deactivated account opens again. The previous service stays in the history |
| `Suspend` | - | Employee in service and not suspended; becomes `Suspended` (not a termination) |
| `Resume` | - | Only `Suspended`; returns to the status before the suspension |

A new position brings its grade, and a new department its cost center, unless they are sent. Every choice follows the rules of `CreateEmployee` (an active company and its department, branch, position of the department, grade, cost center; a line manager in service who is not the employee or one of their reports; an employment type of the new branch's country) and `Org.HeadcountOverflow` (a position over its approved headcount warns, or is refused with `Block`).

### Preview
- Verb / Route: `POST api/JobChanges/Preview`
- Permission: `HrEmployee.JobChange`, on an employee in the user's scope (else 404)
- Request: `employeeId`, `type` (`Transfer`, `Promotion`, `Rehire`, `Suspend`, `Resume`), `effectiveDate`, `reason` (required, up to 500), the fields of the type (see the table), `overrideReason` (ignored here)
- Response data: `employee` (`id`, `code`, `nameAr`, `nameEn`), `type`, `effectiveDate`, `scheduled` (bool: the date is after today: show "تاريخ مستقبلي: سيظهر «مجدول»" and the button "حفظ وجدولة"), `before` and `after` (job cards as `job` of `GetEmployeeById`: the "مقارنة قبل وبعد" table; for a rehire `after.hireDate` and `after.probationEndDate` are the new period's), `serviceStatusBefore`, `serviceStatusAfter`, `changes` (the fields that change, as in `GetHistory`: mark them in the table), `countryChange` (`from`, `to`, or `null`: the branch moves to another country, whose rules apply from the effective date), `overHeadcount` (bool: show the warning), `needsConfirmation` (`SameDay`, `Backdated`: ask for `overrideReason` before saving), `scheduledChanges` (the employee's changes waiting for their date: `id`, `type`, `effectiveDate`)
- Errors: as `Save`
- Status: Ready on `feature/hr-p3`

```json
{ "employee": { "id": 12, "code": "EMP-0012", "nameAr": "أحمد سامي", "nameEn": "Ahmed Samy" }, "type": "Transfer", "effectiveDate": "2027-01-01",
  "scheduled": true, "before": { "...": "job card" }, "after": { "...": "job card" }, "serviceStatusBefore": "Active", "serviceStatusAfter": "Active",
  "changes": [ { "field": "Location", "before": { "id": 1, "code": null, "nameAr": "فرع القاهرة", "nameEn": "Cairo" },
                 "after": { "id": 3, "code": null, "nameAr": "فرع الرياض", "nameEn": "Riyadh" }, "beforeText": null, "afterText": null } ],
  "countryChange": { "from": "EG", "to": "SA" }, "overHeadcount": false, "needsConfirmation": [], "scheduledChanges": [] }
```

### Save
- Verb / Route: `POST api/JobChanges/Save` ("حفظ التغيير" / "حفظ وجدولة")
- Permission: `HrEmployee.JobChange`, on an employee in the user's scope (else 404)
- Request: as `Preview`, with `overrideReason` (up to 500) when `needsConfirmation` is not empty
- Response data: `id` (the change, also in `outId`), `status` (`Applied` or `Scheduled`), `effectiveDate`, `overHeadcount` (bool: show the headcount warning); `message` "The change was saved to the job history." / "تم حفظ التغيير في السجل الوظيفي.", or for a later date "The change was scheduled. It shows as scheduled and takes effect on its date." / "تمت جدولة التغيير. يظهر في السجل «مجدول» ويسري في تاريخه."
- Errors: 400 `errors.<field>`: "This field is required." (`reason`, `effectiveDate`, a rehire's `startStatus`); "This field is not changed by this type of change." / "هذا الحقل لا يتغير بهذا النوع من التغيير."; `errors.type` "This change does not change any job data." / "هذا التغيير لا يغيّر أي بيانات وظيفية." (a transfer or promotion with nothing new); "The start status is Onboarding, Probation, or Active only."; "The probation must end after the hire date."; the choice messages of `CreateEmployee` (such as "Choose a position of the chosen department." on `positionId`, "The line manager cannot be one of the employee's reports." on `managerEmployeeId`, "Choose an available employment type."); "The value of this field is not valid." (an unknown type, an id of `0`, a manager with a `noManagerReason`). 401; 403; 404. 409: "The change cannot take effect before the employee's latest change. The job history is only added to." / "لا يمكن أن يسري التغيير قبل آخر تغيير للموظف، فالسجل الوظيفي لا يُعدَّل بأثر سابق." (`data.latestDate`); "Another change of this employee takes effect on the same day. Confirm it with a reason to save it." / "يوجد تغيير آخر للموظف يسري في نفس اليوم. أكّده بذكر السبب لحفظه." or "The change takes effect in the past. Confirm it with a reason to save it." / "التغيير يسري بأثر رجعي. أكّده بذكر السبب لحفظه." (`data.needsConfirmation`); "The employee is not in service." / "الموظف ليس في الخدمة."; "Only an employee whose service ended can be rehired." / "إعادة التعيين متاحة فقط لموظف انتهت خدمته."; "Only a suspended employee can be resumed." / "الاستئناف متاح فقط لموظف موقوف."; "The employee is already suspended." / "الموظف موقوف بالفعل."; "This position would have more holders than its approved headcount." (`Block`)
- Status: Ready on `feature/hr-p3`

```json
{ "employeeId": 12, "type": "Transfer", "effectiveDate": "2027-01-01", "reason": "احتياج فريق الواجهات",
  "departmentId": 3, "positionId": 7, "managerEmployeeId": 3 }
```

### GetScheduled
- Verb / Route: `GET api/JobChanges/GetScheduled?employeeId=`
- Permission: `HrEmployee.JobChange`
- Request: `employeeId` (optional: one employee; empty for every employee in the user's scope)
- Response data: by effective date: `id`, `employee` (`id`, `code`, `nameAr`, `nameEn`), `type`, `effectiveDate`, `reason`, `status` (`Scheduled`, or `Failed` when the daily job could not apply it on its date), `failure` (the reason, in the request language, for `Failed`: "The change's job data is no longer available (a closed department or position, or a manager who left). Cancel it and save it again." / "بيانات التغيير الوظيفية لم تعد متاحة (إدارة أو وظيفة مغلقة، أو مدير غادر). ألغِه واحفظه من جديد.", or the 409 message that stopped it, such as the headcount), `createdByNameAr`, `createdByNameEn`, `createdAt`, `changes` (against the job of today, as in `GetHistory`)
- Errors: 400 `errors.employeeId` for `0`; 401; 403
- Status: Ready on `feature/hr-p3`

### Cancel
- Verb / Route: `POST api/JobChanges/Cancel`
- Permission: `HrEmployee.JobChange`, on an employee in the user's scope (else 404)
- Request: `id` (a scheduled or failed change)
- Response: `message` "The scheduled change was cancelled." / "تم إلغاء التغيير المجدول."; `outId` = the change id
- Errors: 400 `errors.id` for `0`; 401; 403; 404; 409 "Only a scheduled change can be cancelled." / "يمكن إلغاء التغيير المجدول فقط." (already applied or cancelled)
- Status: Ready on `feature/hr-p3`

## Employee import

Screen ش02, tab "الاستيراد وجودة البيانات": HR imports employees from an Excel file in five steps: upload, map the columns, validate the rows, commit, and read the error report (P3-A6). Every endpoint needs `HrEmployee.Import`; a batch is seen only by the user who uploaded it (another user's batch: 404). Phase 3: when the installation switches off `Features.Employees`, these endpoints answer 404.

**The file:** `.xlsx` only, the first sheet, the headers on row 1, one employee per row after it (empty rows are skipped). At most `Import.MaxRows` rows (system setting, `300` to start, 10 to 1000); the size limit is that of documents. A date may be an Excel date or the text `yyyy-mm-dd`, `yyyy/m/d`, `d/m/yyyy`, or `d-m-yyyy`. The file itself is not kept, only its headers and rows.

**Fields** (`key`: what the column holds; * always required):

| key | Value |
|---|---|
| `code` | Employee code, up to 30; empty: the next code of `General.EmployeeCodePattern` (a warning) |
| `nameAr` *, `nameEn` * | Names, up to 200 |
| `email` * | Email. An email of an active account without an employee file links the employee to that account, with its names (a warning); an account with a file, or an inactive one, is an error |
| `userName` | The new account's user name (English letters, digits, `- . _`); empty: the part of the email before `@`, with a number when it is used |
| `phone` | Up to 30 |
| `company` * | Company code |
| `branch` * | Branch name (Arabic or English) of that company |
| `department` * | Department code |
| `position` * | Position name (Arabic or English) of that department |
| `grade` | Grade code; empty: the position's grade |
| `costCenter` | Cost center code; empty: the department's |
| `managerCode` | The line manager's employee code: an employee, or an earlier row of the file (made first) |
| `noManagerReason` | Why there is no line manager, up to 500 |
| `employmentType` | Employment type name (Arabic or English), available in the branch's country |
| `hireDate` * | Hire date |
| `startStatus` | `Onboarding`, `Probation`, or `Active`; empty: `Active` |
| `contractType` | First contract type name; a fixed term needs `contractEndDate`, an indefinite one has none |
| `contractEndDate` | After the hire date |

`Hiring.RequiredFields` makes more of them required row by row, as on the create form: `Phone` (`phone`), `LineManager` (`managerCode` or `noManagerReason`), `EmploymentType`, `CostCenter` (unless the department has one), `FirstContract` (`contractType`).

**Row status:** `Valid` and `Warning` rows are imported; `NeedsReview` (an employment or contract type that differs from a known one only in case, spaces, or punctuation: the message names the value meant) and `Error` rows are not; HR corrects the file and uploads it again. After the commit a row is `Imported` or `Failed`. Each issue is `{ field, message }` (`field`: the field key, or empty for the row), in the language of the user who ran the step.

**Errors found by Validate:** a required field missing; a value too long; a bad email, user name, date, or start status; a company, branch, department, position, grade, or cost center that is unknown or not active, or of another company or department; a code, email, or user name repeated in the file (the message names the first row); a code of an existing employee; an email of an account with a file or an inactive account; a user name in use; a line manager code of no employee and no earlier row, or of an earlier row that will not be imported; a fixed-term contract without an end; a position over its approved headcount when `Org.HeadcountOverflow` is `Block` (`Warn`: a warning).

**Same file twice:** the codes and emails the first import took refuse the same rows the second time, so it creates no duplicates.

### Upload

`POST /api/EmployeeImport/Upload` (multipart form)

- `file`: the `.xlsx` file. 400 on `file`: missing, not `.xlsx`, too large, not readable as a workbook ("The file could not be read as an Excel workbook."), no headers on row 1, no data rows, or more rows than `Import.MaxRows` (the message says the limit).

Response `data` (`outId` is the batch id):

```json
{
  "batchId": 12,
  "fileName": "employees.xlsx",
  "rowCount": 24,
  "columns": [ { "index": 0, "header": "Employee code" }, { "index": 1, "header": "الاسم بالعربية" } ],
  "fields": [ { "key": "code", "label": "Employee code", "required": false }, { "key": "nameAr", "label": "Name (Arabic)", "required": true } ],
  "suggestedMapping": { "nameAr": 1, "email": 3 },
  "preview": [ { "rowNumber": 2, "cells": ["IMP-001", "منى سعيد", "..."] } ]
}
```

- `fields`: every field with its label in the request language. `suggestedMapping`: field key to column index, for each field whose key or label (in the request language) is a header, ignoring case, spaces, and punctuation. `preview`: the first 10 rows as the file has them (`rowNumber` is the Excel row).

### MapColumns

`POST /api/EmployeeImport/MapColumns`

```json
{ "batchId": 12, "mapping": { "code": 0, "nameAr": 1, "nameEn": 2, "email": 3, "company": 5, "branch": 6, "department": 7, "position": 8, "hireDate": 12 } }
```

- 400 on `mapping.<field>`: an unknown field or a column the file does not have ("The value of this field is not valid."), a column mapped to two fields ("This column is mapped to another field too."), a required field not mapped ("This field is required."). Columns left out are ignored.
- 409 when the batch was committed. Mapping again from a later step sends the rows back to be validated.

Response `data`: `{ "batchId": 12, "preview": [ { "rowNumber": 2, "values": { "code": "IMP-001", "nameAr": "منى سعيد", "phone": null } } ] }`: the first 10 rows by field.

### Validate

`POST /api/EmployeeImport/Validate` with `{ "batchId": 12 }`

Checks every row and returns the report below. 409 "Map the columns first." before `MapColumns`; 409 when the batch was committed. It can run again (after the data changed).

```json
{
  "batchId": 12,
  "fileName": "employees.xlsx",
  "status": "Validated",
  "counts": { "total": 24, "valid": 4, "warning": 2, "needsReview": 1, "error": 17, "imported": 0, "failed": 0 },
  "columns": [ { "index": 0, "header": "Employee code" } ],
  "rows": [
    {
      "rowNumber": 5,
      "status": "Error",
      "cells": ["IMP-005", "موظف", "..."],
      "issues": [ { "field": "email", "message": "The same value is on row 2 of the file." } ],
      "employeeId": null
    }
  ]
}
```

- `rows`: the rows with something to say (`Warning`, `NeedsReview`, `Error`, `Failed`), in file order, with their cells by column index so the frontend can build a corrected file. `status` of the batch: `Uploaded`, `Mapped`, `Validated`, `Committed`.

### Commit

`POST /api/EmployeeImport/Commit` with `{ "batchId": 12 }`

Creates the `Valid` and `Warning` rows in file order, each on its own, through the create-employee rules (P3-A2): a new account with the `Employee` role and a random password (the employee sets theirs with "forgot password"), or the linked account; the hire job record, the status, and the first contract. Each row is read again on today's data; a row refused now (a record closed, an email used since the validation) is `Failed` with its reason and leaves nothing behind, and the others are still imported. An imported row over its position's headcount (`Warn`) keeps a warning. Returns the report (`status` `Committed`, `counts.imported`, `counts.failed`). 409 "Check the rows first." before `Validate`; 409 "This file was already imported. Upload a new file to import more employees." on a committed batch.

### GetErrors

`GET /api/EmployeeImport/GetErrors?batchId=12`

The report of the batch at any step, as `Validate` returns it.

## Documents

Screen ش09 "الوثائق": the employees' documents with their expiry (P3-A7). Phase 3: when the installation switches off `Features.Employees`, these endpoints answer 404.

**Who sees what:** a holder of `HrDocument.List` sees the documents of the employees in their scope; anyone else sees only their own documents (another employee's: 404). Adding or renewing needs `HrDocument.Manage` on an employee in scope (outside it: 404), never one's own file (409 "You cannot change your own file directly. Send a data change request instead."). A document's file opens (`Files/SignUrls`) for its employee and for a holder of `HrDocument.List` who sees the employee; a line manager without the permission cannot open it.

**Numbers:** shown in part (the last 4 characters, the rest `•`). An identity document's number (national id, passport, residence permit, work permit) is shown only to whom the identity field group allows (`HrEmployee.ViewSensitive`, or the employee themself); for others it is `null`, and each view is logged. Numbers are encrypted at rest.

**Status** (`status`), from the dates and `Alerts.DocumentExpiryDays` (30 to start): `MissingData` (an identity document without its number or expiry date; any other without a number and a file), `Expired` (the expiry date has passed), `ExpiringSoon` (it expires within the alert days, the day itself included), `Valid` (otherwise, or no expiry date). An old document saved already expired is kept as history with its status.

**Renewal and history:** renewing adds a new document of the same type and keeps the old one, which points to it (`replacedById`); the new one shows `replaces`. Only a document that is not replaced is current. An identity type has one current document per employee: adding a second answers 409 with the current one, renew it instead.

**Expiry alerts:** the daily job `Documents.ExpiryAlerts` (00:15 UTC) announces each current document of an employee in service whose expiry comes within `Alerts.DocumentExpiryDays`, once per document and expiry date (a corrected date or a renewed document is announced again; a missed day is caught up), to the active holders of `HrDocument.Manage` who see the employee. Notification type `DocumentExpiring` (group `Expiry`): "A document of employee {code} expires on {date}." / "وثيقة للموظف {code} تنتهي في {date}.", `entityType` `EmployeeDocument`, `entityId` the document; it never names the document's file.

The document object (`DocumentVM`):

```json
{
  "id": 41,
  "employee": { "id": 7, "code": "EMP-0007", "nameAr": "أحمد سامي", "nameEn": "Ahmed Samy" },
  "documentType": { "id": 23, "nameAr": "الهوية الوطنية", "nameEn": "National ID" },
  "isIdentity": true,
  "number": "••••••••••4567",
  "issueDate": "2026-02-19",
  "expiryDate": "2026-12-26",
  "notes": "Copy at HR",
  "status": "ExpiringSoon",
  "fileName": "8c1f0e2a9b7d4c3e.pdf",
  "fileOriginalName": "scan.pdf",
  "replacedById": null,
  "replaces": 35,
  "createdAt": "2026-12-16T10:12:44.513"
}
```

### GetDocuments

`POST /api/Documents/GetDocuments` (token)

```json
{ "pageNumber": 1, "pageSize": 20, "employeeId": null, "documentTypeId": null, "status": "ExpiringSoon", "search": "Ahmed", "includeReplaced": false }
```

- `status`: `Valid`, `ExpiringSoon`, `Expired`, `MissingData`; `search`: part of the employee's name (Arabic spelling ignored) or code; `includeReplaced`: the history too. `pageSize` 1 to 100.
- Response `data`: `{ "counts": { "valid": 31, "expiringSoon": 2, "expired": 1, "missingData": 1 }, "documents": [DocumentVM] }`; `totalCount` is the number of documents of the filters. `counts` are the current documents of the filters except `status` (the screen's cards). Soonest expiry first, documents without an expiry last.
- 400: an unknown `status`, a page out of range. 404: `employeeId` outside what the user sees.

### GetExpiring

`POST /api/Documents/GetExpiring` (`HrDocument.List`) with `{ "days": 60 }`

The current documents in scope that expire within `days` (empty: `Alerts.DocumentExpiryDays`; 0 to 365) or have expired, soonest first, as a list of `DocumentVM` (documents with missing data are left out).

### AddDocument

`POST /api/Documents/AddDocument` (`HrDocument.Manage`, multipart form)

- `employeeId` (required), `documentTypeId` (required: a `DocumentType` lookup available in the country of the employee's branch), `number` (up to 50; an identity type follows the country's rule, as in the file's identity section: Egypt's national id is 14 digits, Saudi Arabia's national id and residence permit 10; a passport or work permit is 5 to 20 English letters or digits), `issueDate` (not in the future), `expiryDate` (after the issue date), `notes` (up to 500), `file` (a document file: PDF, Word, Excel, or a scan).
- Response `data`: the saved `DocumentVM`; `outId` its id; `message` "The document was added." / "تمت إضافة الوثيقة.".
- 400 on the field: "Choose an available document type.", the number's rule, the dates, the file. 409 "The employee already has a current document of this type. Renew it instead of adding another." with `data: { "id": 35 }` (the current one).

### ReplaceDocument

`POST /api/Documents/ReplaceDocument` (`HrDocument.Manage`, multipart form)

- `id` (required: the document to renew), then `number`, `issueDate`, `expiryDate`, `notes`, `file` as in `AddDocument`. The type and the employee are the old document's.
- Response `data`: the new `DocumentVM` (with `replaces`); `message` "The document was renewed. The previous one stays in its history." / "تم تجديد الوثيقة. تبقى الوثيقة السابقة في السجل.".
- 404: unknown or outside the scope. 409 "This document was already renewed. Renew the newest one." with `data: { "id": <the newer one> }`.

## Contracts

Screens ش06 "العقود" and ش07 "تحرير / تجديد عقد": work contracts with versions, renewal, and expiry alerts (P3-A8). Phase 3: when the installation switches off `Features.Employees`, these endpoints answer 404.

**Who sees what:** a holder of `HrContract.List` sees the contracts of the employees in their scope (one employee outside it: 404). Adding, editing, and renewing need `HrContract.Manage` on an employee in scope (outside it: 404) and in service (409 "The employee is not in service, so their contract cannot be changed."), never one's own file (409 "You cannot change your own file directly. Send a data change request instead."). A contract file opens as described under Contract files (Employees).

**Pay terms** (`payTerms`, up to 200 characters, such as "850 + 150 USD"): the salary field group. They reach only the employee themself and holders of `HrPackage.View` or `HrPayroll.View` (otherwise `null`, also in `GetVersions`), each view is logged, and they are encrypted at rest. Writing them needs `HrPackage.View` (sending `payTerms` without it: 403, nothing saved); without it the pay terms of the version before are kept. Salary packages themselves come with P10-A2.

**Versions:** a contract is a chain of versions sharing `contractId` (its first version's id); `version` counts from 1 and `change` is `Original`, `Amendment`, or `Renewal`. Only the latest version changes (an older one: 409 "Only the latest version of a contract can be changed." with `data: { "id": <the latest> }`). A version in `Draft` or `AwaitingSignature` is edited as it is. A signed version (`Active`) is never changed: `EditContract` adds an amendment and `RenewContract` adds a renewal, and the earlier versions stay readable. A signed amendment ends the version it amends (`Ended`); a renewal follows its version, which runs to its own end date. Versions are never deleted.

**Status** (`status`): `Draft`, `AwaitingSignature`, `Active` (signed), `Ended` (amended by a signed amendment, or signed with an end date that has passed). The signature statuses are recorded by HR; there is no electronic signature. The contract saved with the employee (`CreateEmployee`) is `Active`, version 1, with the probation days of the hire.

**Periods:** a fixed-term contract (`ContractType.FixedTerm`) needs an end date, an indefinite one (`ContractType.Indefinite`) has none, and the end comes after the start. A contract starts on or after the employee's hire date. A renewal starts after the end of the version it renews, and an amendment of a renewal keeps that rule. Two contracts of an employee may not share a day (409 "The period overlaps another contract of the same employee." with `data: { "contractId": 15 }`); a draft does not count until it moves on.

**Expiry alerts:** the daily job `Contracts.ExpiryAlerts` (00:20 UTC) announces each standing fixed-term contract (signed, with no signed amendment or renewal after it) of an employee in service whose end comes within `Alerts.ContractExpiryDays`, once per contract and end date (a corrected end is announced again; a missed day is caught up), to the active holders of `HrContract.Manage` who see the employee. A renewal still in draft does not stop the alert. Notification type `ContractExpiring` (group `Expiry`): "The contract of employee {code} ends on {date}." / "عقد الموظف {code} ينتهي في {date}.", `entityType` `EmployeeContract`, `entityId` the version; it never names the pay terms. The file's `ContractEnding` action follows the same standing contract.

The contract object (`ContractVM`):

```json
{
  "id": 22,
  "contractId": 9,
  "version": 2,
  "change": "Renewal",
  "employee": { "id": 7, "code": "EMP-0007", "nameAr": "أحمد سامي", "nameEn": "Ahmed Samy" },
  "contractType": { "id": 44, "code": null, "nameAr": "محدد المدة", "nameEn": "Fixed term" },
  "startDate": "2027-01-06",
  "endDate": "2028-01-05",
  "daysLeft": 386,
  "probationDays": null,
  "noticeDays": 60,
  "weeklyHours": 40,
  "payTerms": null,
  "status": "Active",
  "fileName": "c1d2e3....pdf",
  "fileOriginalName": "contract.pdf",
  "createdAt": "2026-12-16T11:02:10.120"
}
```

`daysLeft` counts to the end date while it has not passed (`null` without an end or after it).

### GetContracts

`POST /api/Contracts/GetContracts` (`HrContract.List`)

```json
{ "pageNumber": 1, "pageSize": 20, "employeeId": null, "departmentId": 3, "expiresWithinDays": 30, "status": "Active", "search": "Ahmed" }
```

- One row per contract: its latest version. `departmentId`: the employee's current department; `expiresWithinDays`: 30, 60, or 90 (the end date from today to that day); `status`: `Draft`, `AwaitingSignature`, `Active`, `Ended`; `search`: part of the employee's name (Arabic spelling ignored) or code. `pageSize` 1 to 100.
- Response `data`: a list of `ContractVM`, the soonest end first and contracts without an end last; `totalCount` the number of contracts of the filters.
- 400: another `expiresWithinDays`, an unknown `status`, a page out of range. 404: `employeeId` outside the scope.

### GetVersions

`GET /api/Contracts/GetVersions?id=22` (`HrContract.List`)

Every version of the contract that version `id` belongs to, version 1 first, as a list of `ContractVM`. 404: unknown or outside the scope.

### AddContract

`POST /api/Contracts/AddContract` (`HrContract.Manage`, multipart form)

- `employeeId` (required), `contractTypeId` (required: a `ContractType` lookup available in the country of the employee's branch), `startDate` (required), `endDate`, `probationDays` (0 to 365), `noticeDays` (0 to 365), `weeklyHours` (1 to 168), `payTerms` (see Pay terms), `status` (`Draft`, `AwaitingSignature`, or `Active`; `Draft` when left out), `file` (a document: PDF, Word, Excel, or a scan).
- Response `data`: the saved `ContractVM` (version 1); `outId` its id; `message` "The contract was added." / "تمت إضافة العقد.".
- 400 on the field: `contractTypeId` "Choose an available contract type."; `endDate` "A fixed-term contract needs an end date.", "An indefinite contract has no end date.", or "The contract must end after its start date." / "يجب أن تكون نهاية العقد بعد تاريخ بدايته."; `startDate` "The contract cannot start before the hire date." / "لا يمكن أن يبدأ العقد قبل تاريخ التعيين."; a refused file. 409 on an overlap (see Periods).

### EditContract

`POST /api/Contracts/EditContract` (`HrContract.Manage`, multipart form)

- `id` (required: the latest version), then the fields of `AddContract` without `employeeId`. A draft or a version awaiting signature changes as it is (a file left out keeps its file); a signed version gets an amendment, the next version, without the old file.
- Response `data`: the saved `ContractVM`; `message` "The contract was saved. A signed contract keeps its previous version in the history." / "تم حفظ العقد. العقد الموقّع يحتفظ بإصداره السابق في السجل.".
- 404: unknown or outside the scope. 409: not the latest version; a signed contract that has ended ("The contract has ended. Renew it instead." / "انتهى العقد. جدّده بدلاً من تعديله."); an overlap. 400 as in `AddContract`, and on `startDate` "A renewal starts after the end of the previous version." for an amendment of a renewal.

### RenewContract

`POST /api/Contracts/RenewContract` (`HrContract.Manage`, multipart form)

- `id` (required: the latest version, signed and with an end date, ended or not), then the fields of `AddContract` without `employeeId`: the new version's type, period, and terms. `startDate` comes after the renewed version's end.
- Response `data`: the new `ContractVM` (`change` `Renewal`); `message` "The contract was renewed as a new version. The previous version stays in the history." / "تم تجديد العقد بإصدار جديد. يبقى الإصدار السابق في السجل.".
- 409: not the latest version; not signed ("Only a signed contract can be renewed. Edit the version awaiting signature instead." / "لا يُجدَّد إلا عقد موقّع. عدّل الإصدار الذي ينتظر التوقيع بدلاً من ذلك."); no end date ("A contract without an end date is not renewed." / "العقد غير المحدد المدة لا يُجدَّد."); an overlap. 400 on `startDate` "A renewal starts after the end of the previous version." / "يبدأ التجديد بعد نهاية الإصدار السابق.", and as in `AddContract`.

## Letters

Screen ش08 "الخطابات": letters from templates, previewed and issued as a PDF in the employee's documents (P3-A9). Phase 3: when the installation switches off `Features.Employees`, these endpoints answer 404.

**How a letter is made:** the server fills the template of the type and language with the employee's data and wraps it in the header, footer, and logo of the employee's company (by the current job record); the frontend shows that HTML and turns it into a PDF in the browser (no PDF on the server), then sends the PDF to `Issue`. The HTML is one block: `<div class="hr-letter" dir="rtl|ltr" lang="ar|en">` with `<header class="hr-letter-header">` (`<img class="hr-letter-logo">` as a `data:` URI, so the browser draws it without fetching, `.hr-letter-company`, `.hr-letter-header-text`), `<main class="hr-letter-body">`, and `<footer class="hr-letter-footer">`; a missing value shows as `<span class="hr-letter-missing">[label]</span>`. The frontend styles these classes.

**Types** (`type`): `Offer`, `SalaryCertificate`, `ExperienceCertificate`, `Warning`, `Contract`; **languages** (`language`): `ar` (right to left), `en` (left to right). The installation starts with a template for every type and language.

**Placeholders**, written `{{key}}` in a template: `employeeName`, `employeeCode`, `position`, `department`, `companyName` (in the letter's language), `hireDate`, `endDate` (the day the service ended: resigned or terminated; missing while the employee is in service), `salary` (the pay terms of the employee's standing contract, see Contracts; salary packages come with P10-A2), `recipient` and `details` (typed in the screen; `details` keeps its lines), `issueDate` (today), `reference`. Dates are written `dd/MM/yyyy`. Every value is HTML-encoded.

**Who:** `Preview` and `Issue` need `HrLetter.Issue` on an employee in scope (outside it: 404), in service or not, never oneself (409 "You cannot change your own file directly. Send a data change request instead."; an employee asks through a request, P4). A letter carrying the pay, a `SalaryCertificate` or any template using `{{salary}}`, also needs `HrPackage.View` (403 otherwise), even when it comes from an employee request; showing the pay is logged as a view of the salary group.

**References:** `<company code>/<year>/<number>`, such as `ELITE/2026/0001`, counted per company and year. `Preview` shows the reference the issue will take, so the PDF carries it; `Issue` refuses another (409 "Another letter took this reference. Preview the letter again." with `data: { "reference": "ELITE/2026/0002" }`), which happens when another letter of the company was issued in between.

**The PDF and who opens it:** the issued PDF is an employee document of type `DocumentType.Letter` ("خطاب" / "Letter"), its `notes` the reference, so it appears in `Documents/GetDocuments`. Its file opens (`Files/SignUrls`) for the employee, and for a holder of `HrDocument.List` or `HrLetter.Issue` who sees the employee; a letter carrying the pay also needs `HrPackage.View` or `HrPayroll.View`. The letter keeps the HTML it was issued from, encrypted at rest, and its issuer.

### GetTemplates

`GET /api/Letters/GetTemplates` (`HrLetter.Issue` or `HrSettings.Manage`; otherwise 403)

```json
{
  "templates": [ { "id": 3, "type": "SalaryCertificate", "language": "ar", "body": "<h3>شهادة راتب</h3><p>...{{salary}}...</p>", "updatedAt": null } ],
  "placeholders": [ { "key": "employeeName", "label": "Employee name" }, { "key": "endDate", "label": "Service end date" } ]
}
```

The labels are in the request's language.

### SaveTemplate

`POST /api/Letters/SaveTemplate` (`HrSettings.Manage`)

```json
{ "type": "Warning", "language": "ar", "body": "<h3>إنذار</h3><p>{{employeeName}}</p><p style=\"color: #b00\">{{details}}</p>" }
```

- Replaces the template of the type and language. `body` up to 20,000 characters.
- Text formatting only: the tags `p`, `br`, `b`, `strong`, `i`, `em`, `u`, `h1` to `h4`, `ul`, `ol`, `li`, `table`, `thead`, `tbody`, `tr`, `th`, `td`, `div`, `span`, `hr`, with the quoted attributes `class`, `style`, `dir`, `align`, `colspan`, `rowspan`; a value may not hold `javascript:`, `url(`, `expression`, `@import`, or a backslash; a literal `<` is written `&lt;`.
- Response `data`: the saved template; `message` "The template was saved." / "تم حفظ القالب.".
- 400 `errors.body`: "The template uses unknown placeholders: salaryy, boss." / "القالب يستخدم حقولاً غير معروفة: ..."; "The template may use text formatting only: paragraphs, headings, bold, lists, and tables. Scripts, links, images, frames, and comments are not allowed." / "القالب يقبل تنسيق النص فقط: ..."; an unknown `type` or `language`.

### Preview

`POST /api/Letters/Preview` (`HrLetter.Issue`)

```json
{ "employeeId": 7, "type": "ExperienceCertificate", "language": "ar", "recipient": "إلى من يهمه الأمر", "details": null }
```

- `recipient` up to 200, `details` up to 2,000.
- Response `data`: `{ "html": "<div class=\"hr-letter\" dir=\"rtl\" lang=\"ar\">...</div>", "direction": "rtl", "reference": "ELITE/2026/0001", "missing": [ { "key": "endDate", "label": "Service end date" } ] }`. Issuing waits until `missing` is empty.

### Issue

`POST /api/Letters/Issue` (`HrLetter.Issue`, multipart form)

- The fields of `Preview`, plus `issueKey` (required: a GUID the screen makes once per letter), `reference` (required: the one the preview showed), and `file` (required: the PDF made from the preview; PDF only, within the document size limit).
- The letter is composed again from the data of now. Response `data`: `{ "id": 12, "reference": "ELITE/2026/0001", "employee": { "id": 7, "code": "EMP-0007", "nameAr": "...", "nameEn": "..." }, "type": "ExperienceCertificate", "language": "ar", "issueDate": "2026-12-16", "documentId": 58, "fileName": "...pdf", "fileOriginalName": "letter.pdf", "createdAt": "..." }`; `outId` the letter; `message` "The letter was issued and saved in the employee's documents." / "تم إصدار الخطاب وحفظه في وثائق الموظف.".
- A retry by the same user with the same `issueKey` returns the letter already issued and saves nothing.
- 400: a missing field; `errors.file` with the reason of a refused file (not a PDF, a renamed file, too large). 409 "Complete the missing data before issuing the letter." / "أكمل البيانات الناقصة قبل إصدار الخطاب." with `data: { "missing": [ { "key": "endDate", "label": "Service end date" } ] }`; 409 on a reference taken (see References). 403 and 404 as in Who.

## Assets

Screen ش10 "العهد": company assets and their hand-over to employees (P3-A10). Every endpoint needs `HrAsset.Manage` (403 otherwise). Phase 3: when the installation switches off `Features.Employees`, these endpoints answer 404.

**Rules:** an asset is with one employee at most; handing it again waits for its return (two hand-overs at the same moment: the second is refused like the first). An asset is handed to an employee in scope (outside it: 404) who is in service (onboarding, probation, active, suspended), never to oneself (409 "You cannot change your own file directly. Send a data change request instead."). A return is recorded for any employee in scope, a leaving one too, never by the holder. An asset with an employee is not deactivated. Every change is audited. The open assignments of an employee are listed in the employee file (`Employees/GetEmployeeById`, `openAssets`) and block the clearance of a leaving employee (P6-A2).

**Proof files:** a hand-over and a return may carry a proof (a signed paper scanned: PDF, Word, Excel, or an image, within the document size limit). A proof opens (`Files/SignUrls`) for its employee and for a holder of `HrAsset.Manage` who sees the employee.

### GetAssets

`POST /api/Assets/GetAssets`

```json
{ "pageNumber": 1, "pageSize": 20, "assetTypeId": null, "search": "LAP", "availableOnly": false, "includeInactive": false }
```

- `availableOnly` keeps the active assets nobody holds (the hand-over form's list); `includeInactive` adds the inactive ones; `search` matches the description or the serial. `pageSize` up to 100.
- Response `data`: `[ { "id": 4, "assetType": { "id": 61, "nameAr": "حاسب محمول", "nameEn": "Laptop" }, "description": "Dell Latitude 5440", "serialNumber": "LAP-0042", "isActive": true, "isHanded": true, "holder": { "id": 7, "code": "EMP-0007", "nameAr": "...", "nameEn": "..." } } ]`, by type then description; `totalCount`.
- `holder` is the employee who has the asset now, given only when the user sees that employee (`null` otherwise, while `isHanded` stays `true`).

### SaveAsset

`POST /api/Assets/SaveAsset`

```json
{ "id": 0, "assetTypeId": 61, "description": "Dell Latitude 5440", "serialNumber": "LAP-0042", "isActive": true }
```

- `id` 0 adds an asset; otherwise the asset is edited (unknown: 404). `assetTypeId` is a value of the `AssetType` lookup; `description` up to 200 (required); `serialNumber` up to 100, unique when given.
- Response `data`: the asset as in `GetAssets`; `outId` its id; `message` "The asset was saved." / "تم حفظ الأصل.".
- 400 `errors.assetTypeId` "Choose an available asset type."; 409 "Another asset has this serial or number." / "يوجد أصل آخر بهذا الرقم التسلسلي أو الرقم." with `data: { "id": 3 }`; 409 "The asset is with an employee. Record its return first." / "الأصل مسلّم لموظف. سجّل استرداده أولاً." when deactivating a handed asset.

### GetAssignments

`POST /api/Assets/GetAssignments`

```json
{ "pageNumber": 1, "pageSize": 20, "status": "Handed", "employeeId": null, "assetTypeId": null, "search": null }
```

- `status`: `Handed` (open) or `Returned`, or `null` for both; `employeeId` gives one employee's history (outside the scope: 404); `search` matches the employee's name or code, or the asset's description or serial. Only the employees in scope are listed.
- Response `data`: `[ { "id": 9, "asset": { ...as in GetAssets }, "employee": { "id": 7, "code": "EMP-0007", "nameAr": "...", "nameEn": "..." }, "status": "Handed", "handedOn": "2026-12-01", "handedCondition": "New", "handProofFileName": "...pdf", "handProofOriginalName": "receipt.pdf", "returnedOn": null, "returnedCondition": null, "returnProofFileName": null, "returnProofOriginalName": null } ]`, newest hand-over first (`Returned`: newest return first); `totalCount`.

### Assign

`POST /api/Assets/Assign` (multipart form)

- `assetId`, `employeeId`, `handedOn` (required, not in the future), `condition` (up to 200), `proofFile` (optional).
- Response `data`: the assignment as in `GetAssignments`; `outId` its id; `message` "The asset was handed to the employee." / "تم تسليم الأصل للموظف.".
- 404: an unknown asset, or an employee outside the scope. 409: "The employee is not in service, so no asset is handed to them."; "The asset is inactive."; "The asset is already with an employee. Record its return before handing it again." / "الأصل مسلّم بالفعل لموظف. سجّل استرداده قبل تسليمه مرة أخرى."; one's own file. 400: "The date cannot be in the future."; `errors.proofFile` with the reason of a refused file.

### Return

`POST /api/Assets/Return` (multipart form)

- `id` (the open assignment), `returnedOn` (required, not in the future, not before the hand-over), `condition` (up to 200), `proofFile` (optional).
- Response `data`: the closed assignment; `message` "The return of the asset was recorded." / "تم تسجيل استرداد الأصل.". The asset can be handed again; the assignment stays in the history.
- 404: an unknown assignment, or its employee outside the scope. 409 "This asset was already returned." / "تم استرداد هذا الأصل بالفعل."; one's own file. 400 `errors.returnedOn` "The return cannot be before the hand-over date."; a date in the future.

## Onboarding

Screen ش11 "التهيئة": a new employee's checklist, made from the onboarding template (P3-A11). Phase 3: when the installation switches off `Features.Employees`, these endpoints answer 404.

**When a checklist is made:** once, when an employee is created (`Employees/CreateEmployee`, and the rows of an import) with the start status `Onboarding` or `Probation`, inside the same save; a retry with the same `requestId` makes no second one. An employee saved as `Active` is already working (a file registered late) and gets none; neither does an installation whose template is empty. The summary of `CreateEmployee` gives `hasOnboardingChecklist` and then the `FollowOnboarding` next action.

**Items:** each item copies the template's title, owner, and proof rule, and gets a due date of the start date plus the item's `offsetDays` (negative before it). Owners (`ownerKind`): `Hr` (the holders of `HrOnboarding.Manage` who see the employee), `LineManager` (the user of the employee's line manager when the checklist is made; `Hr` when the employee has no manager with an active account), `User` (`ownerUser`), `Role` (every user of `ownerRole`, such as IT). Statuses (`status`): `NotStarted`, `InProgress`, `WaitingProof`, `Done`. `progress` is the percent of items done (100 only when every item is done). `externalTaskId` links an item to a task in Done; it stays empty until P15-A7. A later change to the template does not touch the checklists already made.

**Who:** a holder of `HrOnboarding.Manage` sees and updates every item of the employees in scope, never of their own checklist (409 "You cannot change your own file directly. Send a data change request instead."); an item's owner (its user, or a user of its role) sees and updates that item wherever the employee is; anyone else gets 404. Every change is audited.

**Notification** (group `ChecklistItem`): when a checklist is made, each owner gets one notification `OnboardingItemsAssigned`, "{count} onboarding items of employee {code} are assigned to you; the first is due on {date}." / "أُسند إليك {count} من بنود تهيئة الموظف {code}، وأولها مستحق في {date}.", with the target `entityType` `OnboardingChecklist` and `entityId` the employee's id (as `GetChecklist` takes).

**Proof files:** a proof (PDF, Word, Excel, or an image, within the document size limit) opens (`Files/SignUrls`) for a holder of `HrOnboarding.Manage` who sees the employee and for the item's owner.

### GetTemplates

`GET /api/Onboarding/GetTemplates` (`HrOnboarding.Manage`)

- Response `data`: the items in order: `[ { "id": 1, "titleAr": "استكمال بيانات ملف الموظف ووثائقه", "titleEn": "Complete the employee file and documents", "ownerKind": "Hr", "ownerUser": null, "ownerRole": null, "offsetDays": 0, "requiresProof": false } ]`; `ownerUser` and `ownerRole` are `{ "id": "...", "nameAr": "...", "nameEn": "..." }` for a `User` or `Role` item.
- The installation starts with six items: complete the file and documents, sign the contract and policies (proof required), register the fingerprint on the branch device, hand over the assets (all `Hr`, day 0), introduce the team (`LineManager`, day 1), and a follow-up meeting after the first month (`LineManager`, day 30).

### SaveTemplate

`POST /api/Onboarding/SaveTemplate` (`HrOnboarding.Manage`)

```json
{ "items": [
  { "id": 1, "titleAr": "استكمال الملف", "titleEn": "Complete the file", "ownerKind": "Hr", "offsetDays": 0, "requiresProof": false },
  { "id": 0, "titleAr": "تجهيز الحاسب والبريد", "titleEn": "Prepare the laptop and email", "ownerKind": "Role", "ownerRoleId": "8c1e...", "offsetDays": -2, "requiresProof": true }
] }
```

- The whole template in its order: an item with `id` 0 is added, an existing item left out is removed. Up to 50 items; titles up to 200 (both required); `offsetDays` from -90 to 365; `ownerUserId` only for `User` (an active user), `ownerRoleId` only for `Role` (an existing role).
- Response `data`: the saved template as in `GetTemplates`; `message` "The onboarding template was saved." / "تم حفظ قالب التهيئة.".
- 400: a missing or too long title, an unknown `ownerKind`, `offsetDays` out of range, a repeated `id`; `errors["items[0].ownerUserId"]` "Choose an active user." / "اختر مستخدمًا نشطًا."; `errors["items[0].ownerRoleId"]` "Choose an existing role." / "اختر دورًا موجودًا.". 404: an `id` that is not an item of the template.

### GetChecklist

`GET /api/Onboarding/GetChecklist?employeeId=7` (signed in; see Who)

- Response `data`: `{ "employee": { "id": 7, "code": "EMP-0007", "nameAr": "...", "nameEn": "..." }, "progress": 43, "itemCount": 7, "doneCount": 3, "items": [ { "id": 31, "employee": { ... }, "titleAr": "...", "titleEn": "...", "ownerKind": "LineManager", "ownerUser": { "id": "...", "nameAr": "...", "nameEn": "..." }, "ownerRole": null, "dueDate": "2026-12-17", "isOverdue": false, "status": "InProgress", "requiresProof": false, "proofFileName": null, "proofOriginalName": null, "notes": "Booked for Sunday", "doneAt": null, "doneBy": null, "externalTaskId": null, "canUpdate": true } ] }`.
- `items` are those the user may see: all of them for `HrOnboarding.Manage` in scope, the user's own items for an owner; `progress`, `itemCount`, and `doneCount` count the whole checklist. `isOverdue`: not done and the due date has passed.
- 404: no checklist for the employee (an employee saved as `Active`), or nothing in it the user may see.

### UpdateItem

`POST /api/Onboarding/UpdateItem` (multipart form; see Who)

- `id`, `status` (required), `notes` (up to 1,000; replaces the item's notes, empty clears them), `proofFile` (optional; replaces the item's proof).
- `Done` records who and when (`doneBy`, `doneAt`); leaving `Done` clears them. An item with `requiresProof` is done only with a proof, already on it or sent now: 409 "This item needs a proof file before it is marked done." / "هذا البند يحتاج ملف إثبات قبل اعتباره منجزًا." otherwise.
- Response `data`: the item as in `GetChecklist`; `outId` its id; `message` "The item was updated." / "تم تحديث البند.".
- 400: a missing or unknown `status`; `errors.proofFile` with the reason of a refused file. 404: an unknown item, or one the user may not change. 409: one's own checklist, a missing proof.

### GetMyItems

`POST /api/Onboarding/GetMyItems` (signed in)

```json
{ "pageNumber": 1, "pageSize": 20, "status": null, "openOnly": true }
```

- The user's items across checklists: their own, their roles', and the `Hr` items of the employees they see when they hold `HrOnboarding.Manage` (never of their own checklist). `openOnly` (default `true`) leaves out the done ones; `status` keeps one status. `pageSize` up to 100.
- Response `data`: items as in `GetChecklist` (each with its `employee`), by due date; `totalCount`.

## Health

### Health
- Verb / Route: `GET api/Health`
- Permission: none (no token)
- Request: -
- Response data: `null`; `isDone: true` and `message` "The service is running." / "الخدمة تعمل."
- Errors: -
- Status: Ready on `feature/hr-p1`
