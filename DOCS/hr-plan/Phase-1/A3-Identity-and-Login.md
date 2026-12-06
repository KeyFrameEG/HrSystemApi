# P1-A3: Identity and login

| Item | Value |
|---|---|
| Status | In Progress |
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
6. **First admin:** the seeder creates one System Admin user from configuration (user secrets), only if no user exists.
7. Messages in `SharedResource`: wrong credentials, inactive account, locked account, password rules.

## Checks

- [ ] Login with the seeded admin gives a token; a wrong password and an inactive user are refused with their messages.
- [ ] Refresh gives a new token; logout makes the refresh token useless.
- [ ] After a role change, the old token answers 401.
- [ ] No password, token, or secret is written in logs or committed files.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
