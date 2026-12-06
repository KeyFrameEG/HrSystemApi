# P1-A3: Identity and login

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P1-A2 |
| Branch | `feature/hr-p1` |
| Screens | Login screen |
| Sources | SRS 7, 9 (NFR-08) |

Read `00-General-Plan.md` first.

## Goal

Users can log in with JWT, stay logged in with refresh tokens, and lose their session when their access changes.

## Scope

1. **Identity:** `ApplicationUser` (name in Arabic and English, email, phone, `IsActive`, `EmployeeId` nullable, preferred language) and `ApplicationRole` (`IsSystem`, `SystemKey`, names in both languages), with ASP.NET Identity stores on the context.
2. **Login** `POST Auth/Login` (email or user name + password): a JWT with the user id, roles, and permissions (claims), plus a refresh token. An inactive user cannot log in. Lockout after repeated failures.
3. **Refresh** `POST Auth/RefreshToken`, **logout** `POST Auth/Logout` (revokes the refresh token).
4. **Passwords:** `POST Auth/ChangePassword`, `POST Auth/ForgotPassword` and `POST Auth/ResetPassword` (reset token by email; the email sender is an interface with a log-only implementation until SMTP settings exist).
5. **Session revocation** in the style of Done's `SessionRevocation.cs`: a session stamp per user; changing roles, permissions, active state, or password ends the user's sessions, and the next request answers 401.
6. **First admin:** the seeder creates one System Admin user, only if no user exists. Changed by the user on 2026-12-06: like Done, the first admin (user name `admin`, email `admin@donehr.local`, password `123456`, set by hash so the password rules do not refuse it; the rules still apply to every other user and to any later change) is fixed in the seeder code, and the JWT signing key is in `appsettings.json`, both committed, as an exception to the no-secrets-in-files rule. A customer installation overrides the key through its own configuration (for example `Jwt__SigningKey`) and changes the admin password after the first login.
7. Messages in `SharedResource`: wrong credentials, inactive account, locked account, password rules.

8. **Automatic database update** (added at the user's request, pattern of Done's `ApplyPendingMigrations`): on every start the API applies the pending migrations and then runs the seeder, before it serves any request, so nobody needs to send a database copy.

## How it was built

- `ApplicationUser : IdentityUser` (string id) and `ApplicationRole : IdentityRole`; `Context` is an `IdentityDbContext`. `UserSession` (one row per login on a device) holds only SHA-256 hashes of the current and the previous refresh token. Migration `P1A3_Identity`.
- Access token: HS256, 30 minutes, claims `sub`, `role`, `perm`, `sid` (session id), `ss` (hash of the security stamp, so the stamp itself is never exposed). Refresh token: 64 random bytes, 7 days, sliding, rotated on every refresh. A rotated refresh token presented again ends its session (leak detection).
- Every request with a token runs one query by primary key (`ISessionValidator`): the session is open and not expired, the user is active, and the stamp matches. No cache, so an ended session stops at once on every server instance.
- `ISessionRevocation` (BLL): `RevokeUserAsync`, `RevokeRoleAsync`, `EndSessionsAsync`. P1-A4 and P1-A5 call it after a change of roles, role permissions, or active state.
- Login: an unknown user and a wrong password get the same message; the inactive message appears only after a correct password. Lockout: 5 failures, 15 minutes. `ForgotPassword` answers the same for any email. Change password keeps the current device (new tokens) and ends the others; a reset ends all sessions and clears a lockout.
- Every endpoint needs a token unless it has `[AllowAnonymous]` (fallback policy). 401 answers with the envelope, `statusCode` 5.
- Email: `IEmailSender` with `LogOnlyEmailSender` (logs the email kind and user id only) until the SMTP settings exist.
- `DatabaseStartup.MigrateAndSeedAsync` runs at start; EF Core takes a database lock (`sp_getapplock`) while it migrates. `DatabaseSeeder` creates the `SystemAdmin` role (`IsSystem`) and, while no user exists, the first admin fixed in its code.

## Checks

- [x] Login with the seeded admin gives a token; a wrong password and an inactive user are refused with their messages: 200 with tokens and role `SystemAdmin`, by user name and by email; wrong password and unknown user both 401 `statusCode` 5 "The user name or password is incorrect."; inactive user 401 "This account is deactivated. Contact the system administrator." (with a wrong password it gets the general message); the 5th wrong password locks the account ("This account is locked after repeated failed attempts...") and a password reset clears the lock.
- [x] Refresh gives a new token; logout makes the refresh token useless: refresh returns a new pair and the new access token works; after logout both the refresh token and the access token answer 401; the old refresh token used again answers 401 and ends the whole session.
- [x] After a role change, the old token answers 401: the role was added through `ISessionRevocation.RevokeUserAsync` (temporary endpoint); the old access token and refresh token answered 401, the next login carried the new role, and another user's session was not touched. Deactivating a user ends their token the same way. Change password and reset password end the other sessions.
- [x] No password, token, or secret is written in logs or committed files: three API logs (549, 1616, and 286 lines) were searched for the admin and test passwords, the signing key, any JWT, any reset link, and refresh tokens: nothing found; the reset email writes only "Email 'PasswordReset' to user <id> was not sent". By the user's exception (scope item 6 and plan section 5.3) the local connection string and the signing key (`appsettings.json`) and the first admin's password (`DatabaseSeeder`) are committed like Done; no server password is in any file; after that change the logs of two more starts (fresh database and `DoneHR_Dev`) were searched again, also for the committed key and password: nothing found. The database holds refresh tokens only as 64-character hashes.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); `has-pending-model-changes`: no changes.
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: the 6 `Auth` endpoints and the 401 refusal are documented; 27 messages in both files (login, session, passwords, the localized Identity errors); no permissions in this part.
- [x] Automatic database update: on a database that did not exist (`DoneHR_Check`) the start applied `P1A2_Initial` and `P1A3_Identity` and seeded the role and the admin; on `DoneHR_Dev` it applied `P1A3_Identity`; the next start logged "No pending migrations." and created nothing.

Runtime checks: 47 of 47 on a throwaway database created by the start itself (temporary test endpoint and database, both removed), run again with the same result after the code review fixes; 19 of 19 on `DoneHR_Dev`.

**Notes for the next parts:**
- Local setup: none, like Done. `appsettings.json` holds the local connection string (`Server=.`, Windows login, `DoneHR_Dev`) and the signing key; pull, run the API, and the database is created or updated by itself with the admin `admin` / `123456`. Checked with a plain `dotnet run --launch-profile http` and no user secrets: 19 of 19. The API does not start if the key is missing or shorter than 32 bytes.
- After changing a user's roles, a role's permissions, or a user's active state, call `ISessionRevocation` (`RevokeUserAsync` or `RevokeRoleAsync`, the latter before a role is deleted).
- Permissions go in the token from role claims of type `HrClaimTypes.Permission` (`perm`); P1-A4 only has to seed them.
- Find system roles by `SystemKey` (`SystemRoleKeys`), never by name.
- `ICurrentUser` has `UserId` (string) and `SessionId`.
- User ids are strings, while the envelope's `outId` is an int: an endpoint that creates a user (P1-A5) returns the id in `data`.
- Throw `NotAuthenticatedException(key)` for a 401 from a service.
