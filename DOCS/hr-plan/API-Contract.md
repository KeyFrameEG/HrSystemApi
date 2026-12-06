# HR System: API Contract

This is the reference the frontend developer integrates against. Every endpoint is written here when its part is finished, in the format below. The endpoint groups with their permissions are in `00-General-Plan.md` section 6, and each part file lists its exact endpoints.

## General rules

- Every URL is under `api/{Controller}/{Action}`, and every one needs a token except `Auth/Login`, `Auth/RefreshToken`, `Auth/ForgotPassword`, and `Auth/ResetPassword`.
- The response is always `RequestResponse`: `isDone`, `message`, `data`, `outId`, `totalCount`, `statusCode` (0 on success), and `errors` on invalid input only.
- The language of messages follows the `Accept-Language` header (`ar-EG` or `en-US`).
- Paging on lists: `pageNumber`, `pageSize`, `sortBy`, `sortType`.
- **403:** the user does not have the action's permission. The body is always the same, whether a policy or a rule inside the endpoint refused.
- **404 / NotFound:** the record does not exist, or is outside the user's scope. Both get the same response on purpose.
- **401:** no token, an expired token, or the session was ended after the user's roles or permissions changed.
- **Sensitive fields** (`00-General-Plan.md` section 4.5) are left out of the response for users without the permission. The frontend shows the field only when it is present.
- **Files** are returned as names; the signed URL for display comes from `POST Files/SignUrls`.
- **Money** is always returned with its currency code, and totals of different currencies are returned separately.
- **Dates** are `yyyy-MM-dd`; attendance times are returned with their time zone offset.

## Refused requests

Every refusal returns the same envelope with `isDone: false` and a localized `message`. `statusCode` says which case it is:

| HTTP | `statusCode` | Case | Extra |
|---|---|---|---|
| 400 | 3 | Invalid input (validation, or a body that cannot be read) | `errors`: an object with one entry per field (camelCase), each an array of messages |
| 401 | 5 | Not signed in: no token, an expired or ended session, or a refused login | `message` says why on the `Auth` endpoints; "Please log in to continue." elsewhere |
| 404 | 2 | The record does not exist or is outside the user's scope | - |
| 409 | 4 | A business rule refused the action | `message` names the rule |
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
            "preferredLanguage": "ar", "employeeId": null, "roles": ["SystemAdmin"], "permissions": [] } }
```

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

## Health

### Health
- Verb / Route: `GET api/Health`
- Permission: none (no token)
- Request: -
- Response data: `null`; `isDone: true` and `message` "The service is running." / "الخدمة تعمل."
- Errors: -
- Status: Ready on `feature/hr-p1`
