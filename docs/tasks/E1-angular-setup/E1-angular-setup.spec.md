# E1 – הקמת פרויקט Angular, Service ל-API ומודלים

**סטטוס:** הושלם
**סעיף במבדק:** §5 | **תלות:** B2 | **מאמץ משוער:** 2 שעות

## מטרה
פרויקט Angular בתיקייה `client/`, עם מודלים ב-TypeScript שתואמים לחוזה של ה-API ושירות אחד שמרכז את כל הקריאות ל-API. המסכים (E2–E5) ישתמשו בשירות הזה, ולא יפנו ל-`HttpClient` ישירות (הפרדת אחריות: Components לתצוגה, Services לתקשורת, RULES.md §7).

## תוצר
| רכיב | תיאור |
|---|---|
| פרויקט Angular | `client/`, Standalone Components, בלי SSR |
| מודלים | `RequestDto`, `PagedResult<T>`, `RequestQuery`, `RequestSummary`, `StatusHistoryEntry`, `UpdateStatusRequest`, `BulkUpdateStatus*`, `ProblemDetails`, וטיפוסי הערכים (סטטוס, עדיפות, מיון) |
| `RequestsApiService` | מתודה לכל נקודת קצה של ה-API |
| חיבור ל-API בפיתוח | Proxy של שרת הפיתוח של Angular: `/api/*` מועבר ל-`http://localhost:5026/*` |
| מסך פתיחה | כותרת המערכת בלבד. הרשימה נבנית ב-E2 |

## נקודות הקצה שהשירות מכסה
| מתודה בשירות | קריאה | מחזירה |
|---|---|---|
| `getRequests(query)` | `GET /requests?page&pageSize&status&priority&organizationName&assignedTo&createdFrom&createdTo&search&sortBy&sortDirection` | `PagedResult<RequestDto>` |
| `getSummary()` | `GET /requests/summary` | `RequestSummary` |
| `getOrganizations()` | `GET /requests/organizations` | `string[]` |
| `getAssignees()` | `GET /requests/assignees` | `string[]` |
| `getHistory(id)` | `GET /requests/{id}/history` | `StatusHistoryEntry[]` |
| `updateStatus(id, body)` | `PATCH /requests/{id}/status` | `RequestDto` |
| `bulkUpdateStatus(body)` | `POST /requests/bulk-status` | `BulkUpdateStatusResponse` |

השירות מחזיר `Observable` ולא מטפל בשגיאות: כל מסך מחליט איך להציג Error, 404 או 409 (E2, E4). פרמטרים ריקים לא נשלחים, כך שהשרת משתמש בברירות המחדל שלו.

## המודלים
- ערכי Enum מגיעים מה-API כשמות (`"InProgress"`, החלטה 7 ב-decisions.md). לכן הם מוגדרים כ-Union של מחרוזות (`'New' | 'InProgress' | ...`), ולצידם מערך קבוע של כל הערכים לשימוש בתפריטי סינון.
- תאריכים מגיעים כמחרוזות ISO, ונשארים `string` במודל. ההמרה לתצוגה נעשית ב-Component עם `DatePipe`.
- `rowVersion` נשמר כמחרוזת Base64 ונשלח חזרה כמו שהוא.
- `ProblemDetails` כולל את השדות הנוספים שה-API מחזיר: `traceId`, `errors` (400), `currentRequest` (409), `currentStatus` ו-`allowedStatuses` (מעבר לא חוקי).

## החבילות (אושרו לפני ההתקנה)
הפרויקט נוצר עם `npx @angular/cli@22.3.0 new` (הגרסה היציבה הנוכחית), בלי התקנה גלובלית של ה-CLI. נוצרות רק החבילות שה-CLI מוסיף לכל פרויקט Angular חדש:
- `@angular/*` (core, common, router, forms, compiler, platform-browser) ו-`rxjs`, `tslib`: הספרייה עצמה.
- `@angular/cli`, `@angular/build`, `typescript`: כלי בנייה ושרת פיתוח (devDependencies).
- `vitest` ו-`jsdom`: הרצת בדיקות היחידה בלי דפדפן (ברירת המחדל של ה-CLI).
- `prettier`: עיצוב קוד אחיד (ברירת המחדל של ה-CLI).

לא מתווספות ספריות UI או ספריות צד שלישי אחרות. `node_modules` לא נשמר ב-Git (`.gitignore` של הפרויקט).

## חיבור ל-API: Proxy ולא CORS
שרת הפיתוח של Angular (פורט 4200) מעביר בקשות `/api/*` ל-API (פורט 5026). מבחינת הדפדפן הכול מגיע מאותו מקור, ולכן אין צורך ב-CORS ואין שינוי בצד השרת. בסביבת ייצור אותו עיקרון ממומש ב-Reverse Proxy שמגיש את האפליקציה ואת ה-API מאותו דומיין, וכתובת הבסיס `/api` לא משתנה.

## לא נכלל
- רשימה, סינון, מיון ודפדוף (E2), חיפוש (E3), עדכון סטטוס (E4), סיכום והיסטוריה (E5).
- שינויים ב-API.

## קריטריוני קבלה
- `client/` נבנה (`ng build`) בלי שגיאות.
- `ng serve` עולה, והבקשה `/api/requests/summary` מגיעה דרך ה-Proxy ל-API ומחזירה 200.
- המודלים תואמים לשמות השדות והטיפוסים שה-API מחזיר.
- בדיקות יחידה לשירות (`HttpTestingController`): כתובת, מתודה, גוף ופרמטרים של כל קריאה, כולל השמטת פרמטרים ריקים.
- `dotnet build` ו-`dotnet test` של צד השרת ממשיכים לעבור.
