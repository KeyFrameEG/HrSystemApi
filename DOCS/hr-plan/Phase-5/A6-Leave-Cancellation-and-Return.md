# P5-A6: Leave cancellation and return from leave

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P5-A5 |
| Step | S3: Leave request (section 7) |
| Branch | `feature/hr-s3` |
| Screens | ش21, ش24 |
| Sources | SRS FR-LV-08; UI/UX section 14 |

Read `00-General-Plan.md` first.

## Goal

An approved leave can be cancelled through its own path, and the actual return date is recorded without silent changes.

## Scope

1. **Cancellation request** on an approved leave: reason; status "cancellation under review" while the leave stays approved until the cancellation is accepted; who approves is the cancellation workflow (setting).
2. **On acceptance:** the used days are returned as an entry; reassigned tasks are not returned automatically.
3. **Return confirmation:** the actual return date compared with the planned one; early or late return opens a handling path (shorten the leave, extend it, or record absence) chosen by HR, never a silent change of days or pay.
4. **Endpoints:** `POST Leave/RequestCancellation`, `POST Leave/ConfirmReturn`, `GET Leave/GetReturnsPending` (HR).

## Rules

- Added to the prototype after the review with the SRS and the UI/UX BA (section 12 of the general plan): employee "طلباتي", requests LV-1032 (cancel) and LV-1018 (return).

## Checks

- [ ] A cancelled leave returns its days once, after approval only.
- [ ] A late return is reported and changes nothing until HR decides.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
