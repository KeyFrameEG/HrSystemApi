# P4-A4: Delegation and escalation

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P4-A3 |
| Step | S7: My approvals (section 7) |
| Branch | `feature/hr-s7` |
| Screens | ش23 (التفويض) |
| Sources | SRS FR-ESS-03, BR-07; UI/UX section 15; scenario 4 |

Read `00-General-Plan.md` first.

## Goal

An approver can delegate for a period, and overdue steps escalate to the next level.

## Scope

1. **Delegation:** delegate, from, to (end not before start), scope (all their steps or chosen request types); `GET Delegations/GetMine`, `POST Delegations/Save`, `POST Delegations/Cancel`.
2. Decisions show "on behalf of" with the original approver. The delegate never approves their own request (scenario 4); delegation gives no access to other data.
3. When an approver is on approved leave and has no delegation, the step follows the workflow fallback rule.
4. **Escalation job:** a step past its escalation hours moves to the next level and notifies; escalation never approves. If no escalation hours are set, no timer.
5. A terminated employee cannot be a delegate (BR-05).

## Checks

- [ ] Scenario 4: the delegate approves the team's requests in the period, but not their own.
- [ ] After the period the delegation stops by itself.
- [ ] An overdue step escalates once and is recorded.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
