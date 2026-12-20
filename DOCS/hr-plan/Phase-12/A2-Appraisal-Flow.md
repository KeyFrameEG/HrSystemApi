# P12-A2: Appraisal flow

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P12-A1 |
| Step | S16: Appraisal (section 7) |
| Branch | `feature/hr-s16` |
| Screens | ش44 |
| Sources | SRS FR-PRF-02, 03; UI/UX section 24 |

Read `00-General-Plan.md` first.

## Goal

An appraisal moves from self to manager to calibration to acknowledgement, with task metrics shown honestly.

## Scope

1. **Steps:** self assessment (save progress, submit when complete), manager assessment with notes and an improvement plan, calibration (HR or sector head with `HrAppraisal.Calibrate`: previous and adjusted score with reason), acknowledgement (means "seen"; optional employee comment), complete.
2. **Objective metrics** section: "no data" until P15-A5 fills it; never zero; values from work cannot be edited by hand without an approved action.
3. Visibility of the manager's assessment to the employee before calibration follows the setting.
4. Manager change during the cycle: the appraisal moves to the new manager, with the history kept.
5. **Endpoints:** `GET Appraisals/GetMine`, `GET Appraisals/GetTeam`, `GET Appraisals/GetAppraisal`, `POST Appraisals/SaveSelf`, `POST Appraisals/SaveManager`, `POST Appraisals/Calibrate`, `POST Appraisals/Acknowledge`.

## Checks

- [ ] Each step is allowed only to its actor.
- [ ] Metrics show "no data" without integration.
- [ ] Acknowledgement is stored as seen, not agreed.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
