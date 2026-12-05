# HR System: API Contract

This is the reference the frontend developer integrates against. Every endpoint is written here when its part is finished, in the format below. The endpoint groups with their permissions are in `00-General-Plan.md` section 6, and each part file lists its exact endpoints.

## General rules

- Every URL is under `api/{Controller}/{Action}`, and every one needs a token except `Auth/Login`, `Auth/RefreshToken`, `Auth/ForgotPassword`, and `Auth/ResetPassword`.
- The response is always `RequestResponse`: `isDone`, `message`, `data`, `outId`, `totalCount`.
- The language of messages follows the `Accept-Language` header (`ar-EG` or `en-US`).
- Paging on lists: `pageNumber`, `pageSize`, `sortBy`, `sortType`.
- **403:** the user does not have the action's permission. The body is always the same, whether a policy or a rule inside the endpoint refused.
- **404 / NotFound:** the record does not exist, or is outside the user's scope. Both get the same response on purpose.
- **401:** no token, an expired token, or the session was ended after the user's roles or permissions changed.
- **Sensitive fields** (`00-General-Plan.md` section 4.5) are left out of the response for users without the permission. The frontend shows the field only when it is present.
- **Files** are returned as names; the signed URL for display comes from `POST Files/SignUrls`.
- **Money** is always returned with its currency code, and totals of different currencies are returned separately.
- **Dates** are `yyyy-MM-dd`; attendance times are returned with their time zone offset.

## Endpoint format

```
### <Name>
- Verb / Route:
- Permission:
- Request: (fields, type, required or not)
- Response data: (fields)
- Errors:
- Status: Planned / Ready on <branch> / Released
```

## Endpoints

(Added here with each part.)
