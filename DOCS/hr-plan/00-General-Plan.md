# HR System: General Plan

Read this file first, before any work on the HR System. It covers the whole business, the screens, the permissions, the technical design, and a table of every part of the work with its status. Each part has its own file in its phase folder, with the detailed scope and the checks.

| Item | Value |
|---|---|
| Scope | Backend only (`DoneHR_API`). A standalone system, outside Done, with its own users, database, and deployment. The frontend consumes the endpoints from `API-Contract.md` |
| Business sources | `docs/HR Module/HR_Module_SRS.md` (SRS) and `docs/HR Module/HR_UIUX_Business_Analysis_Arabic.docx` (UI/UX BA, screens ش01 to ش49), in the workspace root |
| Prototype | The senior's clickable prototype, version of 2026-12-08, used as he sent it: https://claude.ai/artifact/2iiQ5MhfzoxccWPdja7xjr (source in `DOCS/prototype/index.html`; what it changed is in section 2.11). Older versions: v3 of 2026-12-07 is https://claude.ai/artifact/RY5L96jEJT2rmV48J8Nho2, our copy of v3 with the cancelled exchange rate is https://claude.ai/artifact/DQFKxqr7uWco6whaSfogWq, and his first version is `DOCS/prototype/senior-original.html`, https://claude.ai/artifact/SC2CrAf6DLFZBHn4NAi1dQ). The first two pages, "ابدأ هنا" and "الربط مع Done", explain the prototype and the integration; the business starts after them |
| Stack | .NET 10, ASP.NET Core Web API, EF Core, ASP.NET Identity, JWT, SQL Server, SignalR, Hangfire |
| Solution | `DoneHR_API/DoneHR.sln`, layers `DoneHR/API`, `DoneHR/BLL`, `DoneHR/DAL`, `DoneHR/Helper` (the same layers as Done) |
| Base branch | `Main-Branch` |
| Last updated | 2026-12-19 |

---

## 1. How we work

1. Open the parts table (section 9), which lists the parts in delivery order (section 7), and take the first part whose status is `Not Started` and whose "Depends on" parts are all `Done`.
2. Run `git pull` on the phase branch, put your name in "Owner" and set the status to `In Progress` in the table and in the part file, then commit and push that change alone, so the other person knows you took it.
3. Read the part file and implement it. A part file can be used directly as a prompt: "Read `DOCS/hr-plan/00-General-Plan.md`, then `Phase-X/Ay-....md`, and implement that part".
4. When the part is finished and every item in its checks is ticked: rename the part file with `git mv` to add `_DONE` at the end, set the status to `Done` in the table and in the part file, document every endpoint in `API-Contract.md`, then commit and push.
5. When every part of a phase is `Done`, rename the phase folder with `git mv` to add `_DONE`.

**Done at a glance:** a file or folder ending in `_DONE` is finished. Anything without it is still open, and the parts table (section 9) shows who is working on it.

**Statuses:** `Not Started`, `In Progress`, `Done`, `Blocked` (with the reason next to it).

**Branches:** one branch per delivery step, `feature/hr-s<n>` (for example `feature/hr-s1`), from the latest `Main-Branch` (Phases 1 to 3 used one branch per phase, `feature/hr-p<n>`). Both of us work on it, each on a different part, with `git pull` before every push. The step is merged into `Main-Branch` when its parts are done and the checks of every phase it finishes (section 8) pass; its screens then go to the server. `master` takes nothing until QA has tested it.

**Commits:** Conventional Commits, with the part ID. For example: `feat(hr): P3-A2 add CreateEmployee endpoint`. No emojis, and no AI signature.

**Shared files** (`Context`, `DatabaseSeeder`, `SharedResource`, `Program.cs`, `Permission` partial classes, `NotificationTypes`): pull the latest version before editing, add without reordering existing code, and push quickly.

**Migrations:** one migration per part that changes the database, named after the part (for example `P2A2_Departments`). Before adding one, pull and make sure nobody added a migration after yours; two parts never add migrations at the same time without agreeing first. A pushed migration is never edited.

**Fixed rules in every part:**
- Thin controller: one permission and one service call, and the response is `RequestResponse` (section 5.2).
- Every message goes into `SharedResource` in Arabic and English. No hard-coded text.
- Lookups are fetched by `SystemKey`, never by name or value.
- No role name in any condition. Roles are dynamic; rules use permissions and relationships (section 4).
- A record that has history is never deleted: it is deactivated or soft deleted (`IsDeleted`).
- Effective-dated data (job, package, cost rate, policy, shift assignment) is never overwritten: a change adds a new record with its effective date.
- Sensitive fields (identity numbers, bank, salary, package, cost rate, medical reasons) are removed by the API for users without the permission, not hidden by the frontend (section 4.5).
- Every amount is in the system currency, one for all companies (P1-A10); an issued record (payslip, bank file, journal) keeps the currency code it was issued with.
- Country rules (leave, holidays, weekly off days, payroll, bank file) follow the country of the employee's branch, never the company.
- A record outside the user's scope returns NotFound, not 403. An action without its permission returns 403.
- Build only what changed: `dotnet build DoneHR/API/API.csproj`.
- Never copy connection strings, passwords, keys, or customer data into any file or commit.

---

## 2. Business

### 2.1 What the system does

The HR System manages the employee lifecycle from hiring to leaving: the organization structure, employee files, contracts and documents, leave, requests and approvals, offboarding, attendance and time, payroll, performance, recruitment, and HR reports. It serves the employee (self-service), the manager (team, approvals), HR, payroll, and finance.

It is sold to the same companies that buy Done, in Egypt or Saudi Arabia. One installation serves a group of companies, and each company has branches that can be in different countries, with one currency for all (decisions of 2026-12-07, section 2.10). What differs between countries is a country setting and what differs between installations is a system setting (section 2.9), never hard-coded.

### 2.2 Standalone system, and the boundary with Done

The system works completely without Done. Integration is the last phase (Phase 15) and is limited to the points below. Before it, each integration point shows "available after linking with Done" and the system keeps working (for example, timesheet lines are entered by hand, and an appraisal shows "no data" for task metrics instead of zero).

| Data | Direction | Where it appears | Part |
|---|---|---|---|
| Performance metrics (completed tasks, on-time rate, overdue, hours, project progress) | From Done | Appraisal (ش44) | P15-A5 |
| Task hours per project and day | From Done | Timesheets (ش35) | P15-A4 |
| Open tasks due during a leave | From Done | Leave request and approval (ش21, ش24) | P15-A3 |
| Tasks and projects held by a leaving employee, and their reassignment | Both ways | Offboarding (ش28) | P15-A6 |
| Projects and their managers | From Done | Timesheets, project cost (ش42) | P15-A4 |
| Hourly cost rate for project costing | To Done | Packages (ش37) | P15-A8 |
| Employee on leave or terminated (warning when assigning) | To Done | Done task assignment | P15-A8 |
| Deactivating the Done account on the last working day | To Done | Offboarding | P15-A6 |
| Onboarding and clearance items as Done tasks | To Done | ش11, ش28 | P15-A7 |
| Done users present in HR as employees, and the account link (separate accounts linked by employee code or email) | Both ways | Users, employee directory | P15-A2 |

### 2.3 Users and accounts

- The HR System has its own users, roles, and permissions (screen "المستخدمون والصلاحيات", added by the prototype because the system is standalone).
- **HR-only users:** HR creates them inside the system, for example the system admin and HR staff. A user does not need an employee file.
- **Employee accounts:** an employee who uses self-service has a user linked to their employee file. Creating an employee can create the user or link an existing one (ش03).
- **Done users:** after integration, Done's users exist in HR as employees (imported as draft employee files for HR to review, and linked to their Done account), so their performance comes from Done (P15-A2). The two accounts stay separate and are linked by employee code or email; single sign-on is a later decision and is not needed for the system to work (decision 2026-12-06).
- One active employee file per user (BR-01).

### 2.4 Organization model

The group (the installation), then company, then branch and sector, then department (with sub-departments), then position (decisions of 2026-12-07). Sectors, cost centers, and branches belong to a company; a department follows its sector's company. Each department has a head and a cost center, each sector has a head, each employee has a line manager. Each branch has a country, a time zone, the check-in radius, and its biometric devices. An employee works in one company and one branch at a time (job record); the branch's country decides their leave, holidays, weekly off days, payroll, and bank rules, and a transfer to a branch in another country changes them from its effective date. The company choice in the header filters the screens; it is not a scope rule (section 4.3).

### 2.5 The employee

- **Service status** (one at a time, with history): Candidate, Onboarding, Probation, Active, Suspended, Resigned, Terminated. Rehiring opens a new service period and keeps the previous one.
- **Daily availability** is a separate badge, never a status: on leave today, offboarding in progress (UI/UX decision "الفصل بين حالة الخدمة والتوفر اليومي").
- Job data changes only through a job change (transfer, promotion, pay change, rehire, suspend or resume) with an effective date; a future change shows "scheduled" until its date.
- Compensation (salary package) is separate from the hourly cost rate used for projects.

### 2.6 Main workflows

```
Hire:        create employee (new user or existing) -> job data -> first contract -> review -> onboarding checklist
Leave:       request (days excluding weekends and holidays, balance, delegate, task coverage) -> approval steps -> balance updated -> calendar
Request:     certificate / data change / loan / business trip / expense / resignation -> approval steps -> execution
Approvals:   inbox (mine / followed) -> decision with reason -> delegation while away -> escalation after the set hours
Offboarding: resignation or termination -> approved last day -> handover -> clearance -> settlement -> account stopped on the last day -> close
Attendance:  web check-in (GPS) / biometric devices -> daily processing -> automatic deductions -> corrections and justifications -> month-end review of deductions -> overtime (recorded vs approved)
Payroll:     draft -> calculate -> review (no attendance deduction without a decision) -> finance approval -> publish and lock -> payslips, bank file per country, journal
Appraisal:   self -> manager -> calibration -> acknowledgement -> complete
Recruiting:  requisition -> candidates and interviews -> offer -> convert to employee -> onboarding
```

### 2.7 Status maps (UI/UX section 28)

| Record | Main path | Restricted actions |
|---|---|---|
| HR request | Draft (if enabled), submitted, in approval, approved or rejected, executed when needed | Approval does not mean the letter was issued or the money paid. Return for edit and withdraw need policy |
| Leave request | Submitted, in approval, approved or rejected | Cancelling an approved leave is a separate path. The balance effect never repeats on resubmission |
| Timesheet | Draft, submitted, approved, or returned for edit then resubmitted | A partial project approval is not a full approval |
| Payroll run | Draft, calculating, review, awaiting approval, approved, published and locked | No direct change after publishing, and no self-approval |
| Appraisal | Self, manager, calibration, acknowledgement, complete | Acknowledgement means "seen", not "agreed" |
| Offboarding | Submitted, under review, approved, clearance, ready to close, closed | Stopping access on the last day does not wait for clearance |

### 2.8 Pending business decisions (UI/UX section 29)

The backend never assumes a final policy for these. Each one is a setting or two supported behaviours, and the part that holds it builds both.

| Decision | Owner | How the backend handles it | Part |
|---|---|---|---|
| Country, currency, calendar, companies in scope | Decided 2026-12-07 | Several companies in one installation, branches in different countries, one system currency; country settings start from the Egypt and Saudi Arabia templates and follow the branch (sections 2.9, 2.10) | P1-A10, P2-A1, P2-A4 |
| Data required at hiring, and what is completed later | HR | Required fields per step are a setting; drafts allowed by setting | P3-A2 |
| Service status vs daily availability | HR | Separate fields (section 2.5) | P3-A1 |
| Meaning of the current pay value | HR, finance | Package and cost rate are separate records | P10-A2 |
| Who sees pay, cost, and medical documents | HR, finance | Separate permissions per field group (section 4.5) | P1-A4, P3-A1 |
| Reserving pending leave, carry-forward, half day | HR | Settings per leave policy | P5-A1, P5-A3 |
| Task coverage as a condition to approve leave | Work managers, HR | Setting: warning only, approve with a reason, or required | P5-A5 |
| Workflows, delegation, escalation periods, fate of running requests | HR, finance | Configurable workflows with versions | P4-A1, P4-A4 |
| Attendance method and shifts | Decided 2026-12-07 | Web check-in with the phone's GPS inside the branch radius, and biometric devices in the branches, into one record; lateness and absence become automatic deductions reviewed at month end (section 2.10) | P8-A1 to P8-A3, P10-A5 |
| Editing task hours, project approvals, reopening | Project managers, HR | Setting: project approval on or off; reopening by permission | P9-A2 |
| Payroll timing and payment policies | Finance, management | Cut-off day and payroll rules are country settings, written by finance with examples | P10-A3 |
| Onboarding timing, goals, optional features | HR, product owner | Phase flags in settings (section 5.3) | P1-A10 |

### 2.9 Decisions of 2026-12-06

The senior decided the points that change the hours (section 11). A later change request changes the plan and the estimate then.

| Topic | Decision | Part |
|---|---|---|
| PDF | Like the Reqaba project: the backend builds the filled HTML and the frontend turns it into a PDF in the browser. No PDF library and no paid license. An issued letter is uploaded back and saved in the employee's documents | P3-A9, P11-A4 |
| Companies | Replaced on 2026-12-07 (section 2.10). It was: one company per installation, in one country | P1-A10, P2-A1 |
| Attendance | Replaced on 2026-12-07 (section 2.10). It was: web check-in with the phone's GPS only, biometric devices deferred | P8-A1, P8-A2, P8-A3 |
| Payroll rules and bank files | Payroll is calculated inside the system. Finance (the customer's or ours) gives the rules in writing with calculated examples, and they are entered as settings. Bank files start with one format per country: the bank finance chooses for Egypt, and WPS for Saudi Arabia; other banks are added later | P10-A3, P11-A2, P11-A5, P11-A6 |
| Accounts with Done | Separate accounts linked by employee code or email. Single sign-on is decided later | P15-A2 |
| Smart inquiries | Last phase. The provider and its cost are decided later with Eng. Zaro | P14-A2 |

**What differs between countries (country settings, seeded from the Egypt and Saudi Arabia templates, edited by HR and finance; an employee gets the settings of their branch's country, section 2.10):**

1. Weekly off days (Thursday and Friday, Friday and Saturday, Saturday and Sunday) and working hours, including Ramadan hours.
2. Public holidays, updated every year.
3. Leave types and entitlements: annual days and their increase with service, sick leave tiers, maternity, hajj, marriage, bereavement, exams, carry forward.
4. Social insurance: employee and employer rates and caps, which may differ by nationality.
5. Income tax brackets, or no income tax.
6. End-of-service formula, by service years and termination reason.
7. Overtime multipliers (normal day, night, rest day).
8. Probation length and notice period.
9. Payroll cut-off day, pay day, and rounding.
10. Bank file format (WPS in Saudi Arabia).
11. Required documents and their expiry alerts, identity number rules, and the banks list.
12. Attendance rules: grace minutes and the automatic deduction rules (P10-A5).

**What is one value for the whole installation (system settings):** the currency (P1-A10), the employee code pattern (one code sequence for all companies), Hijri display, the default language, alerts, phase flags, whether organization records need their names in both Arabic and English (P2-A1), and whether filling a position beyond its approved headcount only warns or is refused (`Org.HeadcountOverflow`, P2-A3).

### 2.10 Decisions of 2026-12-07

After the prototype demo the project manager changed three points, and the senior updated the prototype (v3). They replace the companies and attendance rows of section 2.9.

| Topic | Decision | Part |
|---|---|---|
| Companies and countries | One installation holds several companies (the prototype's example: one company with branches in Cairo and Riyadh, another with a branch in Alexandria). Each branch has a country, and the country's rules (leave, holidays, weekly off days, social insurance, tax, end of service, bank file or WPS) follow the branch, even inside one company. One currency for all companies (USD in the prototype), so totals add up across companies. A company choice in the header filters the screens. Creating an employee chooses the company and the branch | P1-A10, P2-A1, P2-A2, P2-A4, P3-A1, P3-A2, P5-A1, P5-A2, P10-A3, P11-A2, P11-A5 |
| Attendance | Web check-in and biometric devices both, into one attendance record. Web: the check-in button appears when the phone's GPS is inside the branch radius (150 m in the prototype); the server checks the location again. Devices: punches are pulled every few minutes; a punch kept on a disconnected device is pulled later with its original time, so no wrong lateness is counted; a device user number not linked to an employee stays pending until HR links it. The daily board shows the source of each punch and its deduction | P8-A1 to P8-A4 |
| Device type | Open: the device type and how it connects (direct pull, device push, or file) wait for the project manager. The device-independent part (devices, employee mapping, raw punches, push endpoint, file import, sync job) is built now; the connector is P8-A7, `Blocked` until then | P8-A3, P8-A7 |
| Automatic deductions | Lateness after the grace period (15 minutes, then all late minutes are deducted), early leave, absence, and missing punches become salary deductions automatically. Hour pay = basic / 30 / 8 and day pay = basic / 30; every rule is a setting. At month end HR or payroll approves each deduction or makes an exception with a reason, recorded with who made it, and the employee gets full pay; an approved permission, business trip, or leave for the same day makes the exception automatically. The payroll run is not sent for approval while a deduction has no decision, and the decisions lock when it is sent. The employee sees their provisional deductions in My HR, can submit a justification, and sees them on the payslip | P10-A5, P8-A5, P11-A1 to P11-A4 |

### 2.11 Currency decision and the prototype of 2026-12-08

The senior's prototype of 2026-12-08 is the reference as he sent it. It keeps the screens, roles, statuses, and rules of v3; what changes for the backend is below.

| Topic | Decision | Part |
|---|---|---|
| One currency, no exchange rate (decided 2026-12-13) | Every company and branch works in the one system currency chosen in the settings (for example US dollars), even with a company in Egypt and a branch in Saudi Arabia. There is no exchange rate in the system: packages, insurance caps, tax brackets, totals, payslips, and bank files are all in the system currency. The monthly rate per country planned on 2026-12-07 is cancelled | P1-A10, P10-A3, P11-A1, P11-A2, P11-A5 |
| Choosing a person by typing | Every field that chooses an employee is a search box instead of a full list: manager, department head, job change, letters, documents, assets, leave balances, leave delegate, approval delegation, task reassignment, handover, a named approver, packages, device numbers. The account to link when creating an employee works the same way | P3-A1, P3-A2, P3-A3 |
| Arabic spelling in search | The search ignores case, diacritics, and tatweel, and treats أ, إ, آ as ا, ى as ي, and ة as ه. SQL Server's comparison does not do this, so the backend searches a normalized copy of the names (section 5.3) | P3-A1, P3-A3 |
| Branch editing | The branch card is read only, and "تعديل" opens a form of name, city, address, latitude, longitude, and attendance radius, all required. The city is the branch's short label in the org chart and the companies lists ("القاهرة (مصر)"), so it is a field of the form (decided with the senior 2026-12-15; the prototype's card and dialog show it). The company and the country are shown and not edited | P2-A4, P8-A2 |
| Employee file | The overview holds the job facts in one card: company, sector, department, position, grade, employment type, line manager, hire date, branch and country. The header keeps the name, code, service status, and availability | P3-A4 |
| Display only, nothing in the backend | Done's colors and logo, sidebar sections that open and close, the section "مساحتي" renamed "حسابي", and the department form in a dialog over the list | - |

---

## 3. Screens

Screen IDs come from the UI/UX BA. The prototype shows each one; the endpoints are in section 6 and in each part.

| Screen | Content | Part |
|---|---|---|
| Users and permissions (new) | Users, roles and permissions, "who sees what" | P1-A4, P1-A5 |
| ش01 HR dashboard | What needs action today, by period, sector, department, location | P7-A1 |
| ش02 Employee directory | List, filters, availability badge, import tab | P3-A3, P3-A6 |
| ش03 Create employee | Stepped form: person, job data (company and branch first), first contract, review | P3-A2 |
| ش04 Employee file | Tabs: overview (job facts in one card), personal, contact, job and history, contracts, documents, bank and pay, dependents, education and experience, assets, attendance and leave, performance | P3-A4 |
| ش05 Job change | Transfer, promotion, pay change, rehire, suspend or resume, with before and after | P3-A5, P10-A2 |
| ش06, ش07 Contracts | List, add, edit, renew, versions, expiry alert | P3-A8 |
| ش08 Letters | Template, preview, issue, save in documents | P3-A9 |
| ش09 Documents | Expiry tracking, statuses, alert days | P3-A7 |
| ش10 Assets | Handed and returned assets | P3-A10 |
| ش11 Onboarding checklists | Template and per-employee checklist | P3-A11 |
| ش12 Org chart | Sector, department, employees, vacancies | P3-A3 |
| ش13 Sectors and departments | Departments with hierarchy, head, cost center; tab "الشركات والفروع" (companies and their branches) | P2-A1, P2-A2, P2-A4 |
| ش14 Positions and grades | Headcount budget, salary bands | P2-A3 |
| ش15 Locations (branches) | Company, country, address, coordinates, geo-fence, devices count; edit form in a dialog. The time zone and adding a branch have no field or button in the prototype yet; the endpoints support both | P2-A4 |
| ش16 My HR, My team | Self-service summary (with the provisional attendance deductions, P10-A5), team view | P4-A5, P4-A6, P10-A5 |
| ش17, ش18 My requests, request details | List, new request, details, resubmit | P4-A2 |
| ش19 Leave types and policies | Company policies, eligibility, impact review | P5-A1 |
| ش20 Leave balances | Opening, carried, accrued, used, pending, adjustments, available | P5-A3 |
| ش21 Leave request | Details, days and balance, coverage, approval path | P5-A4 |
| ش22 Leave calendar | Monthly, weekly, list | P5-A5 |
| ش23, ش24 Approvals inbox and decision | Mine, followed, delegation, bulk | P4-A3, P4-A4 |
| ش25 Approval workflows | Conditions, steps, escalation, preview | P4-A1 |
| ش26 HR settings | General (system currency), companies and countries, lookups, request types, alerts, work calendar, attendance (methods and deduction rules), payroll (per country), retention | P1-A10, and the parts that add settings |
| ش27, ش28 Offboarding | Cases, departure file: details, handover, clearance, settlement, close, exit interview | P6-A1 to P6-A3 |
| ش29, ش30 Shifts and holidays | Shifts, assignment, holidays, check-in policy | P5-A2, P8-A1 |
| ش31 Daily attendance | Daily board and punches, the source of each punch (web or device), and its deduction | P8-A4, P10-A5 |
| ش32 Check-in | Two tabs: web (mobile-first, the button appears inside the branch radius) and device | P8-A2, P8-A3 |
| Biometric devices (new, "أجهزة البصمة") | Devices of every branch with status and "sync now", employee mapping, raw punches | P8-A3, P8-A7 |
| Attendance deductions (new, "خصومات الحضور") | Month-end review: approve the deduction or make an exception with a reason, approve all pending | P10-A5 |
| ش33 Attendance correction | Request with before and after | P8-A5 |
| ش34 Overtime | Recorded vs approved | P8-A6 |
| ش35 Timesheets | Weekly lines, attendance comparison, decisions | P9-A1, P9-A2 |
| ش36 Pay components | Earnings, deductions, formulas | P10-A1 |
| ش37 Packages and cost rate | Effective-dated package, hourly cost | P10-A2 |
| ش38 Loans and advances | Schedule, statuses, early settlement, postpone | P10-A4 |
| ش39, ش40 Payroll runs | Runs, run workspace, review | P11-A1 to P11-A3 |
| ش41 My payslip | Published payslips with the attendance deduction details, PDF | P11-A4 |
| ش42 Bank file, journal, project cost | Bank file per country (the bank's format for Egypt, WPS for Saudi Arabia), journal by company, project cost | P11-A5, P11-A7 |
| ش43 Appraisal setup | Cycles, templates, weights, scale | P12-A1 |
| ش44 Appraisal | Self, manager, calibration, acknowledgement | P12-A2 |
| ش45 Requisitions | Request against headcount | P13-A1 |
| ش46 Candidates and interviews | Pipeline, candidate file, interviews | P13-A2 |
| ش47 Offers and conversion | Offer, accept, convert to employee | P13-A3 |
| ش48 Reports | Report catalogue, filters, KPI definitions | P7-A2, P14-A1 |
| ش49 Smart inquiries | Natural language questions, optional | P14-A2 |
| Notifications (bell) | List, open the current record, settings per type | P1-A8 |
| Company choice (header) | Filter every HR screen by one company or all | P2-A1 |

---

## 4. Who sees what and does what

**The permission decides what the user can do, and the scope rule decides on which employees and records.** Both must pass together in every endpoint.

### 4.1 Roles

Roles are dynamic (created from the screen). The seeder creates these system roles (`IsSystem`, cannot be deleted):

| Role (SystemKey) | Prototype persona |
|---|---|
| `SystemAdmin` | مسؤول النظام |
| `HrManager` | مسؤول الموارد البشرية |
| `HrSpecialist` | أخصائي الموارد البشرية |
| `PayrollOfficer` | مسؤول الرواتب |
| `FinanceApprover` | المعتمد المالي |
| `Employee` | الموظف (every employee account gets it) |

The other three prototype personas are **relationships, not roles**: the line manager is `Employee.ManagerId`, the department head is `Department.HeadEmployeeId`, the sector manager is `Sector.HeadEmployeeId`, and the project manager comes from the project record (local until integration, then Done). Manager actions on their own team need no permission (SRS 7.1).

### 4.2 Permissions (dynamic)

| Permission | Allows |
|---|---|
| `HrUsers.Manage`, `HrRoles.Manage` | Users screen; roles and their permissions |
| `HrSettings.Manage` | HR settings (ش26), lookups |
| `HrAudit.View` | Audit log and sensitive-view log |
| `HrDashboard.View` | HR dashboard (ش01), within scope |
| `HrOrg.Manage` | Companies, sectors, departments, positions, grades, locations |
| `HrEmployee.List` | Directory and files within scope (4.3) |
| `HrEmployee.ViewAll` | All employees |
| `HrEmployee.Add`, `HrEmployee.Edit` | Create an employee; edit file data |
| `HrEmployee.Delete` | Delete a draft employee file only (soft delete) |
| `HrEmployee.ViewSensitive` | Identity numbers, passport, bank data (viewing is logged) |
| `HrEmployee.JobChange` | Job changes (ش05) |
| `HrEmployee.Import` | Bulk import |
| `HrContract.List`, `HrContract.Manage` | Contracts |
| `HrDocument.List`, `HrDocument.Manage` | Documents |
| `HrLetter.Issue` | Letters (a salary certificate also needs `HrPackage.View`) |
| `HrAsset.Manage` | Assets |
| `HrOnboarding.Manage` | Onboarding templates and checklists |
| `HrOffboarding.Manage` | Offboarding cases, clearance, closing |
| `HrRequest.ViewAll`, `HrRequest.SubmitOnBehalf`, `HrRequestType.Manage` | All requests; submit for another employee; request types |
| `HrWorkflow.Manage` | Approval workflows (ش25) |
| `HrLeave.ViewAll`, `HrLeave.Manage`, `HrLeave.AdjustBalance`, `HrLeaveType.Manage`, `HrHoliday.Manage` | All leave; leave for others and cancellations; balance adjustments; leave types; holidays and work calendar |
| `HrAttendance.ViewAll`, `HrAttendance.Manage`, `HrAttendance.Correct`, `HrShift.Manage` | All attendance; processing and biometric devices; direct correction; shifts |
| `HrAttendance.DecideDeductions` | Attendance deductions: approve or make an exception (added by P10-A5) |
| `HrTimesheet.ViewAll`, `HrTimesheet.Approve` | All timesheets; approve beyond the line manager (override with a reason) |
| `HrPayComponent.Manage` | Pay components |
| `HrPackage.View`, `HrPackage.Manage` | Salary packages (viewing is logged) |
| `HrCostRate.View`, `HrCostRate.Manage` | Hourly cost rate |
| `HrLoan.Manage` | Loans and advances |
| `HrPayroll.View`, `HrPayroll.Prepare`, `HrPayroll.Approve`, `HrPayroll.Publish`, `HrPayroll.Export` | Payroll runs by step; bank file and journal |
| `HrAppraisal.Manage`, `HrAppraisal.Calibrate` | Cycles and templates; calibration |
| `HrRecruitment.Manage` | Requisitions, candidates, interviews, offers |
| `HrReports.View`, `HrReports.Payroll` | Reports; payroll reports |
| `HrAi.Use` | Smart inquiries (ش49) |

- `List` is limited by scope; seeing everything has its own `ViewAll`, as in Technical Support.
- Page permissions decide who opens the page; the data inside is always limited by scope.

### 4.3 Scope rule (row level)

An employee (and their records: requests, leave, attendance, timesheets, documents) is visible to:
- The employee themself.
- Their line manager, and the managers above in the reporting chain.
- The head of their department (and of the parent departments).
- The head of their sector.
- `HrEmployee.ViewAll` holders and System Admin: everybody.
- Apart from `ViewAll` and System Admin, page and list access also needs `HrEmployee.List` (managers get it by default through the relationship check, section 4.4).
- A project manager sees **no employee file**: only the timesheet lines of their projects and the total cost of their project (no rate, no salary).
- Approvers see the request they must decide, and only the fields their step needs. Delegated approval is not delegated access to other data.
- A record outside the scope returns NotFound.
- Companies are not a scope: every HR role sees every company, and the company choice in the header is a filter (`companyId`). Limiting a user to some companies is not in this round.

**Implementation:** an `EmployeeScope` class in the style of Done's `BLL/Infrastructure/DataScope.cs` (an expression translated to SQL in one query), with `Employees(uow)` for every list and `CanView(employee)` for one record (P3-A1). Every place that reads employee data starts from it.

### 4.4 Default permissions of the system roles

| Role | Default permissions |
|---|---|
| `SystemAdmin` | All. No approval step by default; viewing sensitive data is logged |
| `HrManager` | Everything except payroll, packages, cost rate, loans, and payroll reports: `HrDashboard.View`, `HrOrg.Manage`, `HrEmployee.*`, `HrContract.*`, `HrDocument.*`, `HrLetter.Issue`, `HrAsset.Manage`, `HrOnboarding.Manage`, `HrOffboarding.Manage`, `HrRequest.*`, `HrRequestType.Manage`, `HrWorkflow.Manage`, `HrLeave.*`, `HrLeaveType.Manage`, `HrHoliday.Manage`, `HrAttendance.*`, `HrShift.Manage`, `HrTimesheet.*`, `HrAppraisal.*`, `HrRecruitment.Manage`, `HrReports.View`, `HrSettings.Manage` |
| `HrSpecialist` | `HrDashboard.View`, `HrEmployee.List`, `HrEmployee.ViewAll`, `HrEmployee.Add`, `HrEmployee.Edit`, `HrContract.List`, `HrDocument.*`, `HrLetter.Issue`, `HrAsset.Manage`, `HrOnboarding.Manage`, `HrRequest.ViewAll`, `HrLeave.ViewAll`, `HrLeave.Manage`, `HrAttendance.ViewAll`, `HrAttendance.Correct`, `HrTimesheet.ViewAll`, `HrReports.View`. Not `ViewSensitive` (needs a separate grant) |
| `PayrollOfficer` | `HrEmployee.List`, `HrEmployee.ViewAll`, `HrAttendance.DecideDeductions`, `HrPayComponent.Manage`, `HrPackage.*`, `HrCostRate.*`, `HrLoan.Manage`, `HrPayroll.View`, `HrPayroll.Prepare`, `HrPayroll.Publish`, `HrPayroll.Export`, `HrReports.View`, `HrReports.Payroll` |
| `FinanceApprover` | `HrPayroll.View`, `HrPayroll.Approve`, `HrPackage.View`, `HrCostRate.View`, `HrReports.View`, `HrReports.Payroll` |
| `Employee` | None. Self-service works by relationship (own data). Managers use the same role: their team access comes from the relationship |

- The seeder grants these **once only**: in the run that creates the role, or in the run that adds the permission (a later part). If the admin removes a permission, it does not come back.
- System Admin always holds every permission: its list cannot be changed from the screen, so nobody can remove `HrRoles.Manage` from every admin and lock the roles screen.
- Changing a user's roles or a role's permissions ends that user's sessions (P1-A3), so the change applies after a new login.
- Only a System Admin gives or takes the System Admin role, or changes a user who holds it (P1-A5), so a holder of `HrUsers.Manage` cannot raise themself above it. Nobody deactivates themself or takes `HrUsers.Manage` away from themself (users or roles screen), and the last active System Admin cannot be deactivated or lose the role.

### 4.5 Field groups (field level, SEC-02)

| Field group | Who sees it |
|---|---|
| Job data (department, position, manager, hire date, status) | Scope (4.3) |
| Identity and passport numbers | The employee, `HrEmployee.ViewSensitive` (logged) |
| Bank data | The employee, `HrEmployee.ViewSensitive`, `HrPayroll.View` |
| Salary package, payslip amounts | The employee (own published payslip), `HrPackage.View` or `HrPayroll.View` (logged) |
| Hourly cost rate | `HrCostRate.View`. A project manager sees only the project total |
| Attendance deduction amounts | The employee (own), `HrAttendance.DecideDeductions`, `HrPayroll.View`. Managers and the daily board without these see the lateness or absence, not the amount |
| Medical reason and sick leave attachments | The employee, `HrLeave.ViewAll`. Managers and the calendar see the leave type only |
| Interview feedback | The interviewers and `HrRecruitment.Manage` |
| Exit interview notes | `HrOffboarding.Manage` |

The API leaves the field out (not masked on the client). Totals, exports, search suggestions, and error messages follow the same rule.

### 4.6 Approval rules

- An approver never approves their own request; the step goes to the next level (BR-07).
- Delegation has a period and a scope, and the delegate never approves their own request.
- Escalation moves the step to the next level after the set hours. It never means automatic approval.
- No parallel approvals unless a business decision adds them.
- Editing a workflow creates a new version for new requests. What happens to running requests is a business decision (setting, P4-A1).
- A workflow whose step has no approver cannot be activated.
- Bulk approval only on rows the user may decide, never their own request, and the result is reported per request.

### 4.7 Notifications

Through a `NotificationDispatcher` with the `Type` + `Params` pattern (copied from Done), saved in the database and pushed over SignalR (`/hubs/notifications`), respecting each user's settings. Settings are per group of types, the 7 rows of the settings screen; a mandatory group is always delivered (P1-A8).

- The text never holds a salary amount, a medical reason, or a sensitive file name.
- Opening a notification opens the current record and checks the permission again; if access changed, a safe message is shown (scenario 10).
- The writer of an event gets no notification, and nobody gets the same notification twice.
- Types are added with their parts: request submitted, approved, rejected, returned, escalated, delegated; document, contract, and probation expiring; payslip published; appraisal assigned and step due; onboarding and clearance item assigned; timesheet returned; payroll awaiting approval.

### 4.8 Business rules

- BR-01: One active employee file per user.
- BR-02: Leave days exclude weekly off days (shift or company) and public holidays of the company, unless the leave type counts calendar days.
- BR-03: A leave request cannot overlap another approved or pending leave.
- BR-04: A payroll run is locked once published. Corrections go into the next run as adjustments.
- BR-05: A terminated employee cannot be selected for new work, approvals, or delegation.
- BR-06: The cost rate used for project costing is the one effective on the work date.
- BR-07: No self-approval; an absent approver's delegate or the next step takes over.
- BR-08: Timesheet hours per day cannot exceed attendance hours plus a set tolerance, unless the manager overrides with a reason.
- Access stops on the last working day even if clearance is not complete (UI/UX section 17).
- No silent change: a balance, salary, or reassignment changes only through a recorded action with a reason.
- An attendance deduction is never applied or waived silently: each one has a decision with its user, or an automatic exception with its source (P10-A5).
- Country rules follow the employee's branch on the date they apply to.

---

## 5. Technical design

### 5.1 Solution

```
DoneHR/API     -> Controllers, JWT, policies, validators (FluentValidation), Program.cs, file serving, hubs
DoneHR/BLL     -> Services (I*Service + BLL_*Service), ViewModels, AutoMapper profiles, UnitOfWork, scopes, calculators, jobs
DoneHR/DAL     -> Entities, Config (IEntityTypeConfiguration), Context, Migrations, Seeder
DoneHR/Helper  -> RequestResponse, Enums, exceptions, Resources (SharedResource ar-EG / en-US)
```

The layer names and folders are the same as Done, so a pattern can be copied from Done with the same namespaces. Code is copied and adapted, never referenced: the HR System has no project reference to `PixelDone_API`.

### 5.2 Patterns copied from Done

| Topic | Done file (as the pattern) | HR use | Part |
|---|---|---|---|
| Response envelope | `Helper/RequestResponse` | Every endpoint returns `isDone`, `message`, `data`, `outId`, `totalCount` | P1-A2 |
| Base entity | DAL base entity (audit fields, `IsDeleted`, `IsSystem`, `SystemKey`) | Every entity | P1-A2 |
| Permission checks | `API/Services/AccessRules.cs`, `Permission` partial classes, `PermissionResultHandler.cs` | Same | P1-A4 |
| Permission names on screen | `DatabaseSeeder` (`ClaimsArAndEn`) | Arabic and English name per permission | P1-A4 |
| Sessions | `API/Services/SessionRevocation.cs` | Same | P1-A3 |
| Scope | `BLL/Infrastructure/DataScope.cs` | `EmployeeScope` | P3-A1 |
| Uploads and paths | `BLL/Infrastructure/UploadRules.cs`, `UploadPaths.cs` | Same | P1-A7 |
| Private files | `API/Services/FileAccessRules.cs`, `PrivateFiles.cs`, `POST Files/SignUrls` | Every HR file is private, signed URL only (SEC-05) | P1-A7 |
| Notifications | `BLL/Infrastructure/Notifications/` (`NotificationDispatcher`, `NotificationTypes`) | Same, plus settings per type | P1-A8 |
| Localization | `Helper/Resources/SharedResource.*.resx` | Same | P1-A2 |
| Background jobs | Hangfire setup and `HangfireAuthorizationFilter.cs` | Accrual, alerts, escalation, payroll calculation, last-day deactivation | P1-A10 |

### 5.3 Cross-cutting decisions

| Topic | Decision |
|---|---|
| Effective dating | Job assignments, packages, cost rates, policies, and shift assignments have `EffectiveFrom` (and `EffectiveTo`); reads take the record effective on the asked date. Future records show "scheduled" |
| Time | Business dates (hire, leave, payroll period) are dates without time. Attendance punches are stored in UTC with the location's time zone (section 11) |
| Audit (SEC-04) | One `AuditLog` table: entity, id, action, old and new values, user, time, written by `Context.SaveChanges` in the same transaction as the change (P1-A9). A bulk update skips it, so it is used only on records that are not audited. Viewing salary, package, identity, or bank data writes a `SensitiveViewLog` row |
| Encryption (SEC-03) | Identity numbers, IBAN, and salary amounts encrypted at rest with EF value converters (`[Encrypted]`) and ASP.NET Data Protection keys outside the database, in the folder `DataProtection:KeysPath` of each installation; the start stops outside Development when it is not set, and the folder is backed up with the database (P1-A9) |
| Concurrency | `rowversion` on records that two people can change at once: balances, requests, workflow instances, payroll runs, timesheets |
| Private files | Stored outside the web root under `Files:RootPath`, one `StoredFile` row per file, opened only through a signed URL of `Files/SignUrls` (SEC-05). Size limits and the link lifetime are installation configuration (`Files` section). Each area's part registers who may open its files; until then System Admins only (P1-A7) |
| Unique values | A unique name, code, or email has a unique index, is checked before saving (409 with its message), and a save the index refuses because another request took the value at the same moment gets the same 409 (`BLL/Infrastructure/Persistence/DbUpdateErrors.cs`, P1-A6), never 500 |
| Arabic name search | A name search compares normalized text on both sides: lower case, trimmed, no diacritics or tatweel, أ إ آ as ا, ى as ي, ة as ه. The normalized names are stored in their own column, written with the record; the names themselves are stored and shown as typed (P3-A1) |
| Phase flags | Settings say which phases are enabled (section `features`, `Features.{phase}`); endpoints of a disabled phase return 404 (`[Phase(n)]`), its recurring jobs do not run, and `Settings/GetEnabledFeatures` gives the menu (UI/UX section 2, P1-A10) |
| System and country settings | Several companies per installation (decisions of 2026-12-07). Section 2.9 lists the country settings and the system settings. A country setting has one value per supported country (`EG`, `SA`), both seeded on the first start from their templates (`DAL/Seeder/SettingCatalog.cs`, `CountryTemplates.cs`, P1-A10, reworked for the decisions of 2026-12-07); a system setting has one value. Both are effective-dated where they affect calculations. The employee's country is the country of their branch on the date |
| Numbers | Money as `decimal(18,2)` in the system currency (P1-A10); issued records keep the currency code they were issued with; hours as `decimal(9,2)` |
| PDF and Excel | PDF: like the Reqaba project, the backend builds the filled HTML and the frontend turns it into a PDF in the browser; no PDF library on the server (decision 2026-12-06, P3-A9). Excel reading for import: ClosedXML. Report export to Excel is built by the frontend, as in Technical Support |
| Feature for AI | Smart inquiries call an external provider only when enabled, with masked fields (SEC-06) |
| Database updates | The API applies pending migrations and then runs the seeder on every start, before it serves requests (`DatabaseStartup`, pattern of Done's `ApplyPendingMigrations`, P1-A3). A failure stops the start. Nobody sends a database copy: a fresh checkout creates or updates its own database |
| Automated tests | `DoneHR/Tests` (xUnit, from P3-A1) runs rules that have no endpoint of their own yet (the scope matrix, field groups, employee codes, the employee's country, job record rules) on a new SQL Server database built by the real migrations and dropped at the end. The server comes from the environment variable `DONEHR_TEST_SQL` (a connection string without a database), never from a file: `dotnet test DoneHR/Tests/Tests.csproj` |
| Local setup (exception) | Like Done, by the user's decision of 2026-12-06, so a fresh checkout runs with no setup: the local connection string (`Server=.`, Windows login, `DoneHR_Dev`, no password) and the JWT signing key are in `appsettings.json`, and the first admin (`admin`) is fixed in `DatabaseSeeder`, all committed. A customer installation sets its own `ConnectionStrings__HrDb` and `Jwt__SigningKey` through its configuration and changes the admin password after the first login. Passwords of servers, encryption keys, and SMTP settings stay out of committed files |
| Mapping (AutoMapper 14.0.0) | The last free version; it has known deep-recursion advisories (GHSA-rvv3-g6hj-g44x, GHSA-gpwp-5797-mjff, GHSA-6vhm-j9h7-f9gh) fixed only in the licensed versions, so the build shows `NU1903` warnings for it. Rules that keep it safe: never map from a dictionary, `ExpandoObject`, or `object`/interface-typed members; never use a positional record or a constructor-only type as a map destination; a type that points to itself (parent and children) gets `MaxDepth`, or is mapped by hand |

### 5.4 Database (entity groups)

All entities inherit the base entity. Configurations in `DAL/Config/`, with a query filter on `IsDeleted`.

| Group | Entities | Part |
|---|---|---|
| Platform | `ApplicationUser`, `ApplicationRole`, role claims, `UserSession`, `LookupCategory`, `Lookup`, `StoredFile`, `Notification`, `NotificationSetting`, `AuditLog`, `SensitiveViewLog`, `HrSetting` | Phase 1 |
| Organization | `Company` (several), `Sector`, `Department`, `Position`, `Grade`, `Location` (branch, with its company and country), `CostCenter` | Phase 2 |
| Employee | `Employee`, `EmployeeJobRecord` (effective-dated job), `EmployeeStatusHistory`, `EmployeeChangeLog`, `EmergencyContact`, `Dependent`, `Education`, `Experience`, `EmployeeBankAccount`, `EmployeeDocument`, `EmployeeContract` (each version a row), `LetterTemplate`, `IssuedLetter`, `Asset`, `AssetAssignment`, `OnboardingTemplateItem`, `OnboardingChecklist`, `OnboardingItem`, `ImportBatch`, `ImportRow` | Phase 3 |
| Requests and workflow | `RequestType`, `HrRequest`, `HrRequestAttachment`, `WfDefinition`, `WfDefinitionVersion`, `WfStep`, `WfInstance`, `WfInstanceStep`, `WfAction`, `Delegation` | Phase 4 |
| Leave | `LeaveType`, `LeavePolicy`, `WorkCalendar`, `PublicHoliday`, `LeaveBalance`, `LeaveBalanceEntry`, `LeaveRequest`, `LeaveRequestDay`, `LeaveCancellation` | Phase 5 |
| Offboarding | `OffboardingCase`, `HandoverItem`, `ClearanceItem`, `ExitInterview`, `Settlement`, `SettlementLine` | Phase 6, P11-A6 |
| Time | `Shift`, `ShiftAssignment`, `CheckInPolicy`, `Punch`, `BiometricDevice`, `DeviceUser`, `DevicePunch`, `DeviceSyncLog`, `AttendanceDay`, `AttendanceCorrection`, `AttendanceDeduction`, `OvertimeRequest`, `Project` (local reference), `Timesheet`, `TimesheetLine`, `TimesheetDecision` | Phases 8, 9, P10-A5 |
| Payroll | `PayComponent`, `SalaryPackage`, `SalaryPackageLine`, `CostRate`, `Loan`, `LoanInstallment`, `PayrollRun`, `PayrollRunEmployee`, `PayrollRunLine`, `Payslip`, `PayrollAdjustment`, `BankFileFormat`, `BankFileExport`, `JournalExport`, `ProjectCostEntry` | Phases 10, 11 |
| Performance | `AppraisalCycle`, `AppraisalTemplate`, `AppraisalSection`, `AppraisalCriterion`, `Appraisal`, `AppraisalScore`, `Goal`, `DisciplinaryAction` | Phase 12 |
| Recruitment | `Requisition`, `Vacancy`, `Candidate`, `CandidateApplication`, `Interview`, `InterviewFeedback`, `Offer` | Phase 13 |
| Integration | `DoneLink` (user and employee links), `DoneSyncLog`, `ExternalTaskRef` | Phase 15 |

Detailed fields are written in each part, from SRS section 6.1 and the UI/UX field tables, without the Done foreign keys of the SRS (the HR System has its own users and projects).

---

## 6. Endpoints

All under `api/{Controller}/{Action}`, with a token, `Accept-Language`, the standard envelope, and `pageNumber` / `pageSize` / `sortBy` / `sortType` paging (SRS 8.2). Endpoints that change data are POST, and so are the lists that take many filters. Each part lists its exact endpoints, and `API-Contract.md` gets the full contract when the part is finished.

| Controller | Main actions | Permission | Part |
|---|---|---|---|
| `Auth` | Login, RefreshToken, Logout, ChangePassword, ForgotPassword, ResetPassword | Public / token | P1-A3 |
| `Users` | GetUsers, GetUserById, AddUser, EditUser, SetActive, SetRoles, LinkEmployee | `HrUsers.Manage` | P1-A5 |
| `Roles` | GetRoles, GetPermissions, AddRole, EditRole, SetRolePermissions, DeleteRole | `HrRoles.Manage` | P1-A4 |
| `Lookups` | GetLookups (by category), GetCategories, AddLookup, EditLookup, SetActive | GetLookups: token; the others: `HrSettings.Manage` | P1-A6 |
| `Files` | SignUrls, Open | SignUrls: token + file rule; Open: the signed URL (no token) | P1-A7 |
| `Notifications` | GetMyNotifications, MarkRead, GetMySettings, SaveMySettings | Token | P1-A8 |
| `Audit` | GetAuditLog, GetSensitiveViews | `HrAudit.View` | P1-A9 |
| `Settings` | GetSettings, PreviewChanges, SaveSettings (per section, and per country for the country settings), GetCountries | `HrSettings.Manage` | P1-A10 |
| `Org` | Companies (GetCompanies, GetCompany, AddCompany, EditCompany, SetCompanyActive, GetCompanyImpact); Sectors, Departments, Positions, Grades, Locations, CostCenters: Get, Add, Edit, SetActive, GetImpact | Read: token; write: `HrOrg.Manage` | Phase 2 |
| `Employees` | GetEmployees, GetEmployeeById, CreateEmployee, SaveDraft, EditSection, GetOrgChart, GetHistory, ExportMyData | `HrEmployee.*` + scope | P3-A1 to P3-A4 |
| `JobChanges` | Preview, Save, SubmitForApproval, GetScheduled, Cancel | `HrEmployee.JobChange` | P3-A5 (SubmitForApproval: P4-A1) |
| `EmployeeImport` | Upload, MapColumns, Validate, Commit, GetErrors | `HrEmployee.Import` | P3-A6 |
| `Documents` | GetDocuments, AddDocument, ReplaceDocument, GetExpiring | `HrDocument.*` + scope | P3-A7 |
| `Contracts` | GetContracts, AddContract, EditContract, RenewContract, GetVersions | `HrContract.*` + scope | P3-A8 |
| `Letters` | GetTemplates, SaveTemplate, Preview, Issue | `HrLetter.Issue`, `HrSettings.Manage` for the templates | P3-A9 |
| `Assets` | GetAssets, SaveAsset, GetAssignments, Assign, Return | `HrAsset.Manage` | P3-A10 |
| `Onboarding` | GetTemplates, SaveTemplate, GetChecklist, UpdateItem, GetMyItems | `HrOnboarding.Manage`, item owner | P3-A11 |
| `Workflows` | Get, Save, Activate, Stop, Preview | `HrWorkflow.Manage` | P4-A1 |
| `Requests` | GetRequestTypes, SaveRequestType, Submit, GetMyRequests, GetRequestById, Resubmit, Withdraw, GetAll | Token + scope; `HrRequest.*` | P4-A2 |
| `Approvals` | GetInbox, GetDecision, Approve, Reject, Return, BulkApprove | Step holder | P4-A3 |
| `Delegations` | GetMine, Save, Cancel | Token | P4-A4 |
| `SelfService` | GetMyHr, GetMyTeam | Token, relationship | P4-A5, P4-A6 |
| `Leave` | Types and policies, Holidays, Balances, Adjust, Calculate, Request, GetCalendar, Cancel, ConfirmReturn | `HrLeave*` + scope | Phase 5 |
| `Offboarding` | GetCases, Open, ApproveLastDay, Handover, Clearance, Settlement, Close, ExitInterview | `HrOffboarding.Manage`, item owner | Phase 6 |
| `Dashboard` | GetHrDashboard | `HrDashboard.View` + scope | P7-A1 |
| `Reports` | GetCatalogue, Run (per report) | `HrReports.*` + scope | P7-A2, P14-A1 |
| `Shifts` | Shifts, Assignments, CheckInPolicy | `HrShift.Manage` | P8-A1 |
| `Devices` | GetDevices, SaveDevice, SetDeviceActive, SyncNow, GetDeviceUsers, MapDeviceUser, GetRawPunches, ImportFile; Punches (from a device or its agent) | `HrAttendance.Manage`; Punches: the device's API key | P8-A3, P8-A7 |
| `AttendanceDeductions` | GetDeductions, Approve, ApproveAllPending, MakeException, Undo; GetMine | `HrAttendance.DecideDeductions` (read also `HrPayroll.View`); GetMine: token | P10-A5 |
| `Attendance` | CheckIn, CheckOut, GetMyDay, Process, GetDaily, GetDayDetails, RequestCorrection | `HrAttendance.*` + scope | P8-A2, P8-A4, P8-A5 |
| `Overtime` | Request, GetAll | Scope, workflow | P8-A6 |
| `Timesheets` | GetWeek, SaveLines, Submit, Approve, Return, ApproveProjectLines, GetVariance | Scope, project manager | Phase 9 |
| `Payroll` | PayComponents, Packages, CostRates, Loans, Runs (Create, LockInputs, Calculate, GetReview, SubmitForApproval, Approve, Reject, Publish), Payslips, BankFile, Journal, ProjectCost | `HrPay*` | Phases 10, 11 |
| `Appraisals` | Cycles, Templates, GetMine, GetAppraisal, SaveSelf, SaveManager, Calibrate, Acknowledge, Goals, Disciplinary | `HrAppraisal.*`, relationship | Phase 12 |
| `Recruitment` | Requisitions, Vacancies, Candidates, Interviews, Feedback, Offers, ConvertToEmployee | `HrRecruitment.Manage` | Phase 13 |
| `Inquiries` | Ask | `HrAi.Use` | P14-A2 |
| `Integration` | Done link and sync endpoints (service to service) | Integration key | Phase 15 |

---

## 7. Phases

| Phase | Name | Release (SRS 11) | Branch | Parts |
|---|---|---|---|---|
| 1 | Foundation: solution, infrastructure, login, permissions, users, lookups, files, notifications, audit, settings and jobs | R1 | `feature/hr-p1` | A1 to A10 |
| 2 | Organization structure, several companies | R1 | `feature/hr-p2` | A1 to A4 |
| 3 | Employees: scope, create, directory, file, job changes, import, documents, contracts, letters, assets, onboarding | R1 | `feature/hr-p3` | A1 to A11 |
| 4 | Requests, approval workflows, inbox, delegation, self-service | R1 | by step | A1 to A6 |
| 5 | Leave | R1 | by step | A1 to A6 |
| 6 | Offboarding | R1 | by step | A1 to A3 |
| 7 | HR dashboard, core reports, release 1 test | R1 | by step | A1 to A3 |
| 8 | Shifts, attendance, and biometric devices | R2 | by step | A1 to A7 |
| 9 | Timesheets | R2 | by step | A1, A2 |
| 10 | Payroll setup: components, packages, cost rate, payroll rules, loans, attendance deductions | R2 | by step | A1 to A5 |
| 11 | Payroll runs, payslips, exports, end of service, project cost | R2 | by step | A1 to A7 |
| 12 | Performance | R2 | by step | A1 to A3 |
| 13 | Recruitment | R3 | by step | A1 to A3 |
| 14 | Remaining reports and smart inquiries | R3 | by step | A1, A2 |
| 15 | Integration with Done (last step) | After R3 | by step (and a branch in `PixelDone_API` for the Done side) | A1 to A8 |
| 16 | Full test and handover | After R3 | by step | A1 |

**Delivery order (2026-12-19):** the work is delivered screen by screen, and a screen goes to the server when every endpoint it needs is done. Two rules set the order:

1. **The code first:** a screen comes only after everything it needs to work completely. If a part it needs has its own needs, those come before it, and a screen that this work completes is delivered at that point.
2. **Then the prototype:** among what the code allows, the screen higher in the prototype sidebar comes first ("حسابي" first: My HR, My requests, Leave request, Check-in, My payslip, My team, My approvals; then the HR dashboard, employees, organization, leave, time, payroll, performance and recruitment, reports and administration).

A screen is complete in the form the prototype shows for the modules that are switched on: a card of a module that is not built yet (the payslip in My HR before payroll) is hidden by its phase flag, never shown empty or as "under review". Phases 1 to 3 are done and give the screens of users and permissions, settings, organization (ش12 to ش15), employees (ش02 to ش05), contracts, letters, documents, assets, onboarding (ش06 to ش11) and the notifications bell. The phases stay as modules (their numbers are the phase flags `[Phase(n)]`, `Features.*`); the steps below are the order of work:

| Step | Screen | Parts, in order | Screens delivered |
|---|---|---|---|
| S1 | My HR | P4-A1, P4-A2, P5-A1, P5-A2, P5-A3, P4-A5 | ش16 My HR; with it ش25 approval workflows, ش19 leave types and policies, ش20 leave balances, the work calendar tab of ش26, and sending a job change for approval in ش05 |
| S2 | My requests | P4-A3 | ش17 My requests, ش18 request details |
| S3 | Leave request | P5-A4, P5-A5, P5-A6 | ش21 leave request; with it ش22 leave calendar |
| S4 | Check-in | P8-A1, P8-A2, P8-A3 | ش32 check-in (web and device tabs); with it ش29, ش30 shifts and holidays |
| S5 | My payslip | P8-A4, P8-A6, P10-A1, P10-A2, P10-A3, P10-A4, P10-A5, P11-A1, P11-A2, P11-A3, P11-A4 | ش41 My payslip; with it ش31 daily attendance, ش34 overtime, ش36 pay components, ش37 packages and cost rate, ش38 loans, the attendance deductions screen, ش39, ش40 payroll runs, the pay change of ش05, and the payroll tab of ش26 |
| S6 | My team | P4-A6 | ش16 My team |
| S7 | My approvals | P4-A4 | ش23, ش24 approvals inbox and decision, with delegation |
| S8 | HR dashboard | P6-A1, P7-A1 | ش01 HR dashboard |
| S9 | Offboarding | P6-A2, P6-A3, P11-A6, P7-A3 | ش27, ش28 offboarding and the departure file with its settlement; then the release 1 scenario test |
| S10 | Biometric devices | P8-A7 | the biometric devices screen (its connector waits for the device type) |
| S11 | Attendance correction | P8-A5 | ش33 attendance correction |
| S12 | Timesheets | P9-A1, P9-A2 | ش35 timesheets |
| S13 | Bank transfer and journal | P11-A5 | ش42 bank file and journal |
| S14 | Project cost | P11-A7 | ش42 project cost |
| S15 | Appraisal setup | P12-A1 | ش43 appraisal setup |
| S16 | Appraisal | P12-A2, P12-A3 | ش44 appraisal; with it the warnings and disciplinary tab of ش04 |
| S17 | Requisitions | P13-A1 | ش45 requisitions |
| S18 | Candidates and interviews | P13-A2 | ش46 candidates and interviews |
| S19 | Offers | P13-A3 | ش47 offers and conversion to employee |
| S20 | Reports | P7-A2, P14-A1 | ش48 reports, all of them |
| S21 | Smart inquiries | P14-A2 | ش49 smart inquiries |
| S22 | Integration with Done | P15-A1, P15-A2, P15-A3, P15-A4, P15-A5, P15-A6, P15-A7, P15-A8 | the Done integration (last step) |
| S23 | Full test and handover | P16-A1 | full test and handover |

**Order:** Phases 1 to 3 came first, in order. From then on the steps above set the order; inside a step the parts with no dependency between them can run in parallel, one per person. Phase 15 starts only after the Done side endpoints are agreed with the Done team (P15-A1).

**Releases and phase flags:** the releases of SRS 11 (R1 Phases 1 to 7, R2 Phases 8 to 12, R3 Phases 13 and 14) say which release each module belongs to; the delivery order follows the steps. A module's screens are shown only when its phase flag is on (UI/UX: "لا تُعرض شاشات الرواتب أو الحضور بوصفها جاهزة").

---

## 8. Checks at the end of each phase

| Phase | Must be proven before merging |
|---|---|
| 1 | Clean build. The database is created from the migrations on an empty server. Login, refresh, logout, and session revocation after a role change work. The six system roles and every permission exist with Arabic and English names, a restart duplicates nothing, and a removed permission does not come back. A private file opens only by signed URL, and a dangerous or oversized file is rejected. A notification reaches the bell in real time and respects the user's settings. Every change writes the audit log |
| 2 | A department cannot follow itself or its sub-department; codes are unique; deactivating a used department shows its impact and keeps history; no hard delete. Positions show approved vs current headcount. Several companies exist with their sectors, cost centers, and branches; a country setting saved for one country does not change the other; a branch's country decides its rules |
| 3 | Scope matrix: the employee, the line manager chain, the department head, the sector head, `ViewAll`, and an unrelated user, in list, file, history, documents, contracts, and files (NotFound outside scope). Field groups (4.5) are left out for users without the permission, in lists, details, exports, and errors, and sensitive views are logged. Creating from an existing user that already has a file opens the existing file (scenario 1). A future job change shows "scheduled" and applies on its date. Import reports each failed row |
| 4 | A request runs the workflow steps by condition; self-approval goes to the next step; delegation works in its period only and never for the delegate's own request (scenario 4); escalation moves the step and never approves; a rejected request shows its reason and can be resubmitted (scenario 5); bulk approval reports per request; editing a workflow versions it |
| 5 | 5 working days with a holiday in the period (scenario 2): days, balance before and after, overlap and balance rules. Approval updates the balance once, the calendar shows name, period, and status only. Accrual and carry-forward job results match the policy. Cancellation and return follow their paths without silent balance changes |
| 6 | A leaving employee with an open asset and tasks: clearance cannot close while the asset is open, the account stops on the last day even if clearance is not complete (scenario 8), history stays, and the file is not deleted. The exit interview notes are visible to `HrOffboarding.Manage` only |
| 7 | Dashboard numbers match the scope of each role, "no data" differs from zero, currencies are separate. Release 1 scenarios (1 to 5, 8, 10) pass through the API with every role. Every endpoint is in `API-Contract.md` |
| 8 | Check-in inside and outside the geo-fence, refused location (scenario 9), double punch, night shift across midnight. Daily processing gives the right status per case. A correction keeps the original punch. Recorded overtime differs from approved overtime. A device punch from an unlinked number waits until it is linked; punches kept on a disconnected device keep their original time; a duplicate punch is ignored; the board shows each punch's source |
| 9 | 32 hours on two projects with 40 attendance hours (scenario 6): each project manager sees their lines only, the variance shows 8 hours, tolerance and override work, a partial project approval is not a full approval |
| 10 | Package and cost rate are effective-dated and separate; only their permission holders see them; a loan schedule is generated, and an installment not deducted is not shown as paid. Attendance deductions follow their rules (grace, hour and day pay, monthly cap), an approved permission makes an automatic exception, and every decision records its user |
| 11 | A run with a mid-month salary change, unpaid leave, approved overtime, a new joiner, and a loan installment (scenario 7). No duplicate run for the same scope and period. Finance approves (not the preparer). After publishing nothing changes; corrections go to the next run. Each employee gets only their own payslip; no salary leaks through any endpoint. A run is not sent for approval while an attendance deduction has no decision. Employees of Egyptian and Saudi branches in one run get their country's rules. Bank file (converted with the month's saved rate) and journal totals match the run |
| 12 | An appraisal moves through its steps; task metrics show "no data" before integration, never zero; calibration needs its permission; acknowledgement is recorded as "seen" |
| 13 | A requisition over headcount warns or blocks by setting; an accepted offer converts to an employee without duplicating an existing user or file, and opens the onboarding checklist |
| 14 | Each report respects scope and field groups; the smart inquiry never returns a salary or medical data to a user without the permission and can be switched off |
| 15 | With integration enabled: Done users appear in HR as linked draft employees; leave shows the Done tasks due in the period and reassignment happens in Done; timesheets fill from task hours; appraisal metrics come from Done; the Done account stops on the last day; the cost rate reaches Done. With integration disabled, everything still works as before |
| 16 | The 10 scenarios of UI/UX section 28 with every role, the permissions matrix, the verification scripts, and the deploy checklist |

**Phase 1 checks: passed on 2026-12-07** (76 of 76, two starts on an empty throwaway database, removed after):
- Clean build: 0 errors, and no model change without a migration. The 8 migrations alone (`dotnet ef database update`) build the same 18 tables, columns, and indexes as the start does; Hangfire keeps its tables in its own `HangFire` schema.
- Login, refresh (a used refresh token is refused), and logout (both tokens stop) work. `SetRoles`, `SetRolePermissions`, and deactivation end the user's session, and other sessions are not touched.
- The six system roles and the 54 permissions have Arabic and English names. After a restart nothing is duplicated (roles, permissions, grants, users, lookups, settings), no audit row is written, and a permission removed from HR Manager stays removed.
- A private file opens only by its signed URL. A changed signature, expiry, or user is refused, and so is a user without access. Dangerous files (`.exe`, `.exe.pdf`, `.svg`, `.html`), a mismatched content, and an oversized file or request are refused, and nothing is written to disk.
- A notification reaches the open SignalR connection and the bell. A group the user switched off is neither pushed nor stored, and a mandatory group cannot be switched off.
- Every change endpoint writes the audit log with the user who made it, the seed is logged as the system, and the password hash is never written.
- Files and notifications have no caller in Phase 1 yet, so their checks used two temporary endpoints that were removed afterwards.
- Fixed during the checks: `DeleteRole` now writes an audit entry for each grant it removes (see P1-A9).

---

## 9. Parts and status

**Updated whenever a part starts or finishes.** Part `Pn-Am` is the file starting with `Am-` in the `Phase-n` folder (with `_DONE` at the end of the name once finished). Owners are set when the work is split. The done parts of Phases 1 to 3 come first; the rest are in delivery order, each with its step (section 7).

| Part | Work | Depends on | Owner | Status |
|---|---|---|---|---|
| P1-A1 | Solution skeleton: the solution and its four layers on .NET 10 | - | Mustafa | Done |
| P1-A2 | Core infrastructure: base entity, context, unit of work, envelope, errors, localization, mapping, validation, first migration | P1-A1 | Mustafa | Done |
| P1-A3 | Identity and login: users, JWT, refresh, logout, passwords, session revocation | P1-A2 | Mustafa | Done |
| P1-A4 | Dynamic permissions, system roles, default grants, roles screen | P1-A3 | Mustafa | Done |
| P1-A5 | Users screen: HR-only users and employee accounts | P1-A4 | Mustafa | Done |
| P1-A6 | Lookups with system keys | P1-A2 | Mustafa | Done |
| P1-A7 | Private files and signed URLs | P1-A3 | Mustafa | Done |
| P1-A8 | Notifications: dispatcher, SignalR, bell, settings per type | P1-A3 | Mustafa | Done |
| P1-A9 | Audit log, sensitive-view log, encryption at rest | P1-A2 | Mustafa | Done |
| P1-A10 | HR settings, country settings and templates, system currency, phase flags, background jobs (reworked for the decisions of 2026-12-07) | P1-A4 | Mustafa | Done |
| P2-A1 | Companies and sectors, company filter | Phase 1 | Mustafa | Done |
| P2-A2 | Departments and cost centers (per company) | P2-A1 | Mustafa | Done |
| P2-A3 | Positions and grades | P2-A2 | Mustafa | Done |
| P2-A4 | Locations (branches with company and country) | P2-A1 | Mustafa | Done |
| P3-A1 | Employee entity, `EmployeeScope`, field groups, employee code | Phase 2 | Mustafa | Done |
| P3-A2 | Create employee (ش03) | P3-A1 | Mustafa | Done |
| P3-A3 | Directory and org chart (ش02, ش12) | P3-A1 | Mustafa | Done |
| P3-A4 | Employee file tabs (ش04) | P3-A2 | Mustafa | Done |
| P3-A5 | Job changes and history (ش05) | P3-A4 | Mustafa | Done |
| P3-A6 | Bulk import and data quality | P3-A2 | Mustafa | Done |
| P3-A7 | Documents and expiry alerts (ش09) | P3-A4 | Mustafa | Done |
| P3-A8 | Contracts, renewal, versions (ش06, ش07) | P3-A4 | Mustafa | Done |
| P3-A9 | Letters and templates, PDF (ش08) | P3-A8 | Mustafa | Done |
| P3-A10 | Assets (ش10) | P3-A4 | Mustafa | Done |
| P3-A11 | Onboarding checklists (ش11) | P3-A2 | Mustafa | Done |
| P4-A1 | S1: Workflow engine and workflow setup (ش25) | Phase 3 | - | Not Started |
| P4-A2 | S1: Request types and HR requests (ش17, ش18) | P4-A1 | - | Not Started |
| P5-A1 | S1: Leave types and policies (ش19) | P4-A1 | - | Not Started |
| P5-A2 | S1: Work calendar, weekly off days, public holidays (ش30) | P5-A1 | - | Not Started |
| P5-A3 | S1: Leave balances, accrual, carry-forward, adjustments (ش20) | P5-A2 | - | Not Started |
| P4-A5 | S1: My HR (ش16) | P4-A2, P5-A3 | - | Not Started |
| P4-A3 | S2: Approvals inbox, decision, bulk approval (ش23, ش24) | P4-A2 | - | Not Started |
| P5-A4 | S3: Leave request (ش21) | P5-A3 | - | Not Started |
| P5-A5 | S3: Leave decision, task coverage setting, team calendar (ش22, ش24) | P5-A4 | - | Not Started |
| P5-A6 | S3: Leave cancellation and return from leave | P5-A5 | - | Not Started |
| P8-A1 | S4: Shifts and assignments (ش29) | P5-A2 | - | Not Started |
| P8-A2 | S4: Check-in and check-out (ش32) | P8-A1 | - | Not Started |
| P8-A3 | S4: Biometric devices: devices, employee mapping, raw punches, sync job, push endpoint, file import | P8-A2 | - | Not Started |
| P8-A4 | S5: Daily attendance processing and board (ش31) | P8-A2, P5-A5 | - | Not Started |
| P8-A6 | S5: Overtime (ش34) | P8-A4, P4-A3 | - | Not Started |
| P10-A1 | S5: Pay components (ش36) | Phase 3 | - | Not Started |
| P10-A2 | S5: Salary packages, pay change, cost rate (ش37) | P10-A1 | - | Not Started |
| P10-A3 | S5: Payroll rules per country (insurance, tax, end of service, overtime, cut-off) | P10-A1 | - | Not Started |
| P10-A4 | S5: Loans and advances (ش38) | P10-A2, P4-A3 | - | Not Started |
| P10-A5 | S5: Attendance deductions and the month-end review | P10-A2, P8-A4 | - | Not Started |
| P11-A1 | S5: Payroll run lifecycle (ش39, ش40) | Phase 10, P8-A4, P8-A6, P5-A5 | - | Not Started |
| P11-A2 | S5: Payroll calculation engine | P11-A1 | - | Not Started |
| P11-A3 | S5: Review, approval, publish and lock, adjustments | P11-A2 | - | Not Started |
| P11-A4 | S5: Payslips (ش41) | P11-A3 | - | Not Started |
| P4-A6 | S6: My team (ش16) | P4-A3, P5-A5 | - | Not Started |
| P4-A4 | S7: Delegation and escalation | P4-A3 | - | Not Started |
| P6-A1 | S8: Offboarding cases and last day (ش27, ش28) | P4-A3, P5-A5 | - | Not Started |
| P7-A1 | S8: HR dashboard (ش01) | P6-A1, P8-A4, P10-A2 | - | Not Started |
| P6-A2 | S9: Handover, clearance, exit interview | P6-A1, P4-A4 | - | Not Started |
| P6-A3 | S9: Settlement referral, closing, last-day deactivation, data retention | P6-A2 | - | Not Started |
| P11-A6 | S9: End of service and final settlement | P11-A2, P6-A1 | - | Not Started |
| P7-A3 | S9: Release 1 full test | P6-A3 | - | Not Started |
| P8-A7 | S10: Device connector for the chosen device type | P8-A3 | - | Blocked (the device type and connection method are not decided) |
| P8-A5 | S11: Attendance corrections (ش33) | P8-A4, P4-A3 | - | Not Started |
| P9-A1 | S12: Local projects and the weekly timesheet (ش35) | P8-A4 | - | Not Started |
| P9-A2 | S12: Timesheet submit, approvals, variance and tolerance | P9-A1 | - | Not Started |
| P11-A5 | S13: Bank file and journal export (ش42) | P11-A3 | - | Not Started |
| P11-A7 | S14: Project labour cost (ش42) | P11-A3, Phase 9 | - | Not Started |
| P12-A1 | S15: Appraisal cycles and templates, probation review (ش43) | Phase 3 | - | Not Started |
| P12-A2 | S16: Appraisal flow (ش44) | P12-A1 | - | Not Started |
| P12-A3 | S16: Goals and disciplinary actions | P12-A2 | - | Not Started |
| P13-A1 | S17: Requisitions (ش45) | P4-A1 | - | Not Started |
| P13-A2 | S18: Vacancies, candidates, interviews (ش46) | P13-A1 | - | Not Started |
| P13-A3 | S19: Offers and conversion to employee (ش47) | P13-A2 | - | Not Started |
| P7-A2 | S20: Core reports and KPI definitions (ش48, release 1 set) | P7-A1 | - | Not Started |
| P14-A1 | S20: Remaining reports (ش48) | P7-A2, Phase 11, Phase 12 | - | Not Started |
| P14-A2 | S21: Smart inquiries (ش49) | P14-A1 | - | Not Started |
| P15-A1 | S22: Integration contract and the Done side endpoints | Phase 14 | - | Not Started |
| P15-A2 | S22: Done users in HR and the account link | P15-A1 | - | Not Started |
| P15-A3 | S22: Tasks during leave and their reassignment | P15-A2 | - | Not Started |
| P15-A4 | S22: Projects and task hours into timesheets | P15-A2 | - | Not Started |
| P15-A5 | S22: Performance metrics into appraisals | P15-A2 | - | Not Started |
| P15-A6 | S22: Offboarding: handover in Done and Done account stop | P15-A2 | - | Not Started |
| P15-A7 | S22: Onboarding and clearance items as Done tasks | P15-A2 | - | Not Started |
| P15-A8 | S22: Cost rate and availability pushed to Done | P15-A2 | - | Not Started |
| P16-A1 | S23: Full test of the 10 scenarios and handover | Phase 15 | - | Not Started |

---

## 10. Out of scope

From UI/UX section 29 ("عدم إضافة نطاق ضمنيًا"), unless asked as a separate scope request:
- Electronic signature.
- A public jobs portal or posting to external job sites.
- External calendar integration and sending interview invitations outside the system.
- Offline check-in with later sync.
- Currency conversion and exchange rates: the system has one currency (section 2.11).
- A full accounting ledger (the journal is an export only).
- Government portals (Mudad, GOSI, Egyptian Social Insurance) beyond file exports.
- A general form builder (request types are configurable from fixed field sets).
- Parallel approvals.
- The frontend and the native mobile app.
- Excel export from the backend (the frontend builds it, as in Technical Support).

Deferred by the decisions of 2026-12-06 and 2026-12-07 (sections 2.9, 2.10):
- Checking the office network at check-in: web check-in uses the phone's GPS only.
- Single sign-on with Done.
- Bank file formats beyond the first one per country (WPS in Saudi Arabia): added later as new formats.
- Limiting a user to some companies: HR roles see every company.
- The connector of a specific device type, until the type is decided (P8-A7).

---

## 11. Open points for the senior and the project manager

| # | Point | Proposal in this plan |
|---|---|---|
| 1 | Several companies in one installation? | Decided 2026-12-07: several companies, branches in different countries, one currency (section 2.10). It replaced the decision of 2026-12-06 (one company in one country) |
| 2 | Attendance time storage | UTC plus the location's time zone for punches; dates without time for business dates |
| 3 | PDF library (payslips, letters, contracts) | Decided 2026-12-06: like the Reqaba project, the frontend turns the HTML into a PDF in the browser; no library on the server |
| 4 | Excel reading for import | ClosedXML (MIT), in P3-A6 |
| 5 | Login between HR and Done after integration | Decided 2026-12-06: separate accounts linked by employee code or email; single sign-on later |
| 6 | Hosting | One instance and database per customer, like Done |
| 7 | Encryption keys | Data Protection keys stored outside the database, per customer instance: built in P1-A9 as the folder `DataProtection:KeysPath`, which the installation sets and backs up with the database |
| 8 | Prototype additions | Approved by the senior on 2026-12-05 and added to the prototype (section 12); the version in use is the one of 2026-12-08 (section 2.11) |
| 9 | Attendance method and devices | Decided 2026-12-07: web check-in with the phone's GPS and biometric devices, into one record (section 2.10) |
| 10 | Bank file formats and payroll rules | Decided 2026-12-06: finance gives the rules in writing with examples; the first bank format first, others later |
| 11 | Smart inquiries provider and cost | Open: last phase, decided later with Eng. Zaro (P14-A2) |
| 12 | Biometric device type and connection method | Open: waits for the project manager. P8-A7 is `Blocked` until then; the device-independent work (P8-A3) is built |
| 13 | WPS file and social insurance in Saudi Arabia | One currency with no exchange rate is decided (2026-12-13, section 2.11), so they are built in the system currency. Open with finance, as the prototype's overview lists it: the law asks for them in riyals. Nothing before phase 11 waits for it |

---

## 12. Differences between the first prototype and the source files

The senior's first prototype covered the business of both files except these points, found in the SRS or the UI/UX BA. The senior approved them on 2026-12-05, they are in the updated prototype (its overview page lists where to see each one), and the plan includes them:

| Point | Source | Part |
|---|---|---|
| Cancelling an approved leave, and confirming the actual return date | SRS FR-LV-08, UI/UX section 14 | P5-A6 |
| Each user turns HR notification types on or off | SRS FR-ESS-05, UI/UX section 15 | P1-A8 |
| An employee exports their own data (personal data law) | SRS NFR-08 | P3-A4 |
| Done users appear in HR as employees (import as drafts for review), not only an account link | SRS 6.4, and the decision on users (section 2.3) | P15-A2 |
| Warnings and disciplinary actions as records, not only a letter type | SRS FR-PRF-06 (the prototype and the UI/UX BA treat it as a later improvement) | P12-A3 |

After the decisions of 2026-12-06 (section 2.9) the prototype was updated again: the demo company is in Egypt only (the Riyadh branch became an Egyptian branch), settings show the company's country and its rules instead of a country choice, check-in uses the phone's GPS only (no office network, no device import), the bank file starts with one bank format, accounts are linked by employee code or email, and the overview page lists the decisions in a card "قرارات اتحسمت".

The senior's v3 (2026-12-07) adds the changes of section 2.10: the check-in screen has two tabs (web and device), the new screens "أجهزة البصمة" and "خصومات الحضور", the company choice in the header, the tab "الشركات والفروع" in sectors and departments, the tab "الشركات والدول" and the deduction rules in the settings, and the company and branch in creating an employee. Its overview page lists them in a card of the client's requests.

The senior's version of 2026-12-08 is built on his v3 and replaces it; its changes are in section 2.11. Its overview page lists two open points: the device type (section 11, point 12) and the riyal amounts of Saudi Arabia (section 11, point 13).
