# HR System: API Contract

This is the reference the frontend developer integrates against. Every endpoint is written here when its part is finished, in the format below. The endpoint groups with their permissions are in `00-General-Plan.md` section 6, and each part file lists its exact endpoints.

## General rules

- Every URL is under `api/{Controller}/{Action}`, and every one needs a token except `Auth/Login`, `Auth/RefreshToken`, `Auth/ForgotPassword`, and `Auth/ResetPassword`.
- The response is always `RequestResponse`: `isDone`, `message`, `data`, `outId`, `totalCount`, `statusCode` (0 on success), and `errors` on invalid input only.
- The language of messages follows the `Accept-Language` header (`ar-EG` or `en-US`).
- Paging on lists: `pageNumber`, `pageSize`, `sortBy`, `sortType`.
- **403:** the user does not have the action's permission. The body is always the same, whether a policy or a rule inside the endpoint refused.
- **404 / NotFound:** the record does not exist, or is outside the user's scope. Both get the same response on purpose.
- **401:** no token, an expired token, or the session was ended after the user's roles or permissions changed.
- **Sensitive fields** (`00-General-Plan.md` section 4.5) are left out of the response for users without the permission. The frontend shows the field only when it is present.
- **Files** are returned as names; the signed URL for display comes from `POST Files/SignUrls`.
- **Money** is always returned with its currency code, and totals of different currencies are returned separately.
- **Dates** are `yyyy-MM-dd`; attendance times are returned with their time zone offset.

## Refused requests

Every refusal returns the same envelope with `isDone: false` and a localized `message`. `statusCode` says which case it is:

| HTTP | `statusCode` | Case | Extra |
|---|---|---|---|
| 400 | 3 | Invalid input (validation, or a body that cannot be read) | `errors`: an object with one entry per field (camelCase), each an array of messages |
| 404 | 2 | The record does not exist or is outside the user's scope | - |
| 409 | 4 | A business rule refused the action | `message` names the rule |
| 500 | 1 | Unexpected error | General message only; the detail is in the server log |

`errors` is left out of the response when there are none. A value of the wrong type (in the body or the query) gives the field "The value of this field is not valid." / "قيمة هذا الحقل غير صحيحة."; nested fields are named with dots (`address.floor`). A missing or unreadable body gives the key `body`. Example of a 400 from a validation rule:

```json
{ "isDone": false, "message": "The submitted data is not valid.", "data": null, "outId": 0, "totalCount": null, "statusCode": 3,
  "errors": { "fullName": ["'Full Name' must not be empty."] } }
```

`Accept-Language`: any `en` value (`en`, `en-US`, `en-GB`) gives English and any `ar` value gives Arabic, in the header's order; with no header or another language the answer is Arabic.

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

## Health

### Health
- Verb / Route: `GET api/Health`
- Permission: none (no token)
- Request: -
- Response data: `null`; `isDone: true` and `message` "The service is running." / "الخدمة تعمل."
- Errors: -
- Status: Ready on `feature/hr-p1`
