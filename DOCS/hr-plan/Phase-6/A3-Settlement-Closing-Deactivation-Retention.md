# P6-A3: Settlement referral, closing, last-day deactivation, data retention

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P6-A2 |
| Step | S9: Offboarding (section 7) |
| Branch | `feature/hr-s9` |
| Screens | ش28 (التسوية، الإغلاق) |
| Sources | SRS FR-OFF-04, 05, NFR-07; UI/UX section 17; scenario 8 |

Read `00-General-Plan.md` first.

## Goal

The account stops on the last day, the case closes when clearance is complete, and old data is anonymized after the retention period.

## Scope

1. **Settlement before payroll is enabled:** a finance referral with an attachment and a status; no computed amounts. P11-A6 replaces it with the calculation.
2. **Last-day job:** on the approved last day, the user is deactivated and sessions end, the status becomes Resigned or Terminated, even if clearance is incomplete; the case then shows "service ended, clearance incomplete" for escalation (scenario 8).
3. **Closing** `POST Offboarding/Close`: needs clearance complete; keeps all history; termination is never deletion.
4. **Retention job:** after the retention period from settings, terminated employees' personal data is anonymized or archived by the setting; job and payroll history stays.

## Checks

- [ ] Scenario 8: the account stops on the last day while clearance is still open, and the case shows the escalation state.
- [ ] A closed case keeps every record readable by HR.
- [ ] Anonymization removes personal fields and keeps the history counts.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
