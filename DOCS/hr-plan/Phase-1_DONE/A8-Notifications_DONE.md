# P1-A8: Notifications: dispatcher, SignalR, bell, settings per type

| Item | Value |
|---|---|
| Status | Done |
| Owner | Mustafa |
| Depends on | P1-A3 |
| Branch | `feature/hr-p1` |
| Screens | Notifications (bell), ش26 (التنبيهات) |
| Sources | SRS FR-ESS-05, 8.4; UI/UX section 15 |

Read `00-General-Plan.md` first.

## Goal

Parts can raise a notification with one call; users get it in real time, read it in the bell, and choose which HR types they receive.

## Scope

1. **Entities:** `Notification` (user, type, params JSON, entity type, entity id, read, created) and `NotificationSetting` (user, type, enabled).
2. **Dispatcher** copied from Done's `NotificationDispatcher` (`Type` + `Params`, text built in the reader's language), skipping the actor, removing duplicates, and respecting each user's settings.
3. **SignalR hub** `/hubs/notifications` with JWT; a new notification is pushed to the user's connections.
4. **Endpoints** (token): `POST Notifications/GetMyNotifications` (paging, unread count), `POST Notifications/MarkRead`, `GET Notifications/GetMySettings`, `POST Notifications/SaveMySettings`.
5. **Types** in `NotificationTypes`, each with an Arabic and English text; parts add their types. Some types can be marked mandatory by HR settings (cannot be switched off).
6. Texts never include salary amounts, medical reasons, or sensitive file names (section 4.7).

## Checks

- [x] A test notification reaches the bell in real time and is stored: a user connected to `/hubs/notifications` receives `ReceiveNotification` at once (on every open tab), with its text in the user's own language (`PreferredLanguage`: "System Admin decided on the request LV-1031" for an English user, the Arabic text with the actor's Arabic name for an Arabic one), its params, the record to open, and the actor's name; the row is stored, and a user with no open connection gets the row too. `GetMyNotifications` returns it with the text in the request's language, newest first, with paging (`totalCount`), `unreadOnly`, and `unreadCount`; each user sees only their own. `MarkRead` (ids, or `all`) answers the unread count left in `outId`, ignores another user's ids, sets `ReadAt`, and tells the user's other tabs (`NotificationsRead`). Without a token: 401 on the four endpoints and on the hub (also a bad token, and a token whose session was logged out).
- [x] A user who switched a type off does not get it; a mandatory type is still delivered: `GetMySettings` lists the 7 groups of the settings screen in both languages, all on, two mandatory ("A request awaiting your decision", "An escalated or delegated approval"). After `SaveMySettings` switches "A decision on your request" off, that user gets no row and no push while another user still does; switched on again, delivered again. Switching a mandatory group off answers 409 "This notification type is mandatory and cannot be turned off." / "هذا النوع من الإشعارات إلزامي ولا يمكن إيقافه.", and a mandatory group is delivered even with a stored "off". An unknown, empty, or missing group: 400 on its row. Twelve first saves of one user at once: no 500 (some 409 "The record was changed by someone else."), one row per group.
- [x] The actor does not get their own event; no duplicate: the acting user gets no row and no push; a user listed twice gets one row and one push; an inactive user gets nothing.
- [x] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors (the 12 `NU1903` AutoMapper warnings only); migration `P1A8_Notifications` added (`Notifications`, `NotificationSettings`), `has-pending-model-changes`: no changes.
- [x] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name: the 4 `Notifications` endpoints and the hub are documented; 10 new keys in both files (98 each: 3 messages and the 7 group names); no new permission (token only).

Runtime checks: 51 of 51 on a throwaway database (removed after), with a SignalR client over long polling, through a temporary endpoint and two temporary types that were deleted before the commit. The 91 checks of P1-A7, 102 of P1-A6, 82 of P1-A5 and 58 of P1-A4 still pass. `DoneHR_Dev` is upgraded by the next start. The log has no error, token, or password.

**Decisions:**
- **Settings per group, not per type:** the settings screen of the prototype (ش15) has 7 rows, each a group of types (a request awaiting your decision; a decision on your request; escalation or delegation; a document, contract, or probation about to end; a payslip; an appraisal; an onboarding or clearance item). Every type belongs to one group, and a user switches groups on and off. A group with no saved row is on.
- **Mandatory groups:** "A request awaiting your decision" and "An escalated or delegated approval" are mandatory, as in the prototype. HR changes which groups are mandatory from the settings (alerts section, P1-A10).
- **The text is not stored:** a notification keeps its type and params; the text is built when it is read (request language) or pushed (the recipient's `PreferredLanguage`), with `{actor}` filled by the acting user's name in that language. Texts are in `SharedResource` under `Notification_{Type}`.
- **A failed notification never fails the action:** the action is saved before the notification is raised, so the dispatcher logs a failure instead of answering 500 (the user would repeat the action). A push that fails is logged; the notification is in the bell on the next load.
- The hub is `/hubs/notifications` (the plan's name; the SRS's `/notificationHub` is Done's hub, and this system is separate). The token comes in the `access_token` query, as the SignalR client sends it.

**Notes for the next parts:**
- Raise a notification after the action is saved and its transaction committed: `await _dispatcher.NotifyAsync(new NotificationRequest(NotificationTypes.X, userIds, new Dictionary<string, string> { ["request"] = code }, new NotificationTarget("HrRequest", id)))`. Pass everyone the event concerns; the dispatcher removes the actor, repeats, inactive users, and users who switched the group off.
- A new type: a constant and its group in `NotificationTypes` (the dictionary), and its text in both `SharedResource` files as `Notification_{Type}`. An unregistered type throws (a programming error). Texts never hold a salary amount, a medical reason, or a sensitive file name; params hold codes and names only.
- The frontend opens the record of `entityType` / `entityId` through its normal endpoint, which checks access again (scenario 10).
