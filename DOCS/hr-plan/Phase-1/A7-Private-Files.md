# P1-A7: Private files and signed URLs

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P1-A3 |
| Branch | `feature/hr-p1` |
| Screens | Every screen with attachments |
| Sources | SRS SEC-05, UI/UX section 27 (files) |

Read `00-General-Plan.md` first.

## Goal

Every HR file is stored privately and opens only through a short-lived signed URL for a user allowed to see it.

## Scope

1. **Upload rules** copied from Done's `UploadRules` and `UploadPaths`: kinds (document, image), allowed extensions and content checks, size limits per kind (from settings), path traversal protection.
2. **Storage** outside the web root, in folders per area (`Employees/{id}/Documents`, `Contracts`, `Letters`, `Requests`, `Payslips`, `Candidates`). A `StoredFile` row per file (owner area, owner id, original name, size, uploader).
3. **Signed URLs:** `POST Files/SignUrls` (list of file names) returns a URL per file the user may open; `GET Files/Open` validates the signature and expiry. Copied from Done's `PrivateFiles` and `FileAccessRules`.
4. **File rules** registry: each area registers a rule (`CanOpen(user, file)`) in its part; until then only System Admin opens files.
5. Replacing a file keeps the old one when history matters (documents, contracts), and deletes it only when the part says so.

## Checks

- [ ] A dangerous or oversized file is rejected with its message.
- [ ] A file opens with a valid signed URL, and not after expiry or with a changed signature.
- [ ] A user without the rule gets no URL for the file.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
