# P1-A8: Notifications: dispatcher, SignalR, bell, settings per type

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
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

- [ ] A test notification reaches the bell in real time and is stored.
- [ ] A user who switched a type off does not get it; a mandatory type is still delivered.
- [ ] The actor does not get their own event; no duplicate.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
