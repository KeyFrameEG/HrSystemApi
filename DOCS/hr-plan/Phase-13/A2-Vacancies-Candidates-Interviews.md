# P13-A2: Vacancies, candidates, interviews

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P13-A1 |
| Step | S18: Candidates and interviews (section 7) |
| Branch | `feature/hr-s18` |
| Screens | ش46 |
| Sources | SRS FR-REC-02; UI/UX section 25 |

Read `00-General-Plan.md` first.

## Goal

HR tracks candidates through stages and interviews, with confidential feedback.

## Scope

1. **Vacancy:** from a requisition, description, requirements, status.
2. **Candidate:** contact, CV (private file), experience, notes, history; duplicate detection (email, phone) and "worked here before" flag.
3. **Pipeline stages** (screening, interview, offer, accepted, rejected) as a setting proposed for HR approval.
4. **Interview:** date, duration, place or meeting link, interviewers, notes; feedback visible to the interviewers and `HrRecruitment.Manage` only; no external invitation sending.
5. **Endpoints:** `POST Recruitment/GetVacancies`, `SaveVacancy`, `GetCandidates` (board by stage), `SaveCandidate`, `MoveStage`, `ScheduleInterview`, `SaveFeedback`.

## Checks

- [ ] A duplicate candidate is detected.
- [ ] Feedback is hidden from users outside the interview.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
