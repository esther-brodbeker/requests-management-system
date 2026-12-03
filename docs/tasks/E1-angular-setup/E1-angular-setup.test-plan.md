# E1 – תוכנית בדיקות

**סטטוס:** הושלם

## בדיקות יחידה (`requests-api.service.spec.ts`)
`HttpTestingController` מחליף את השרת: הבדיקה בודקת את הבקשה שהשירות שולח, ומחזירה תשובה מדומה. אין צורך ב-API פעיל.

| # | בדיקה | תוצאה צפויה |
|---|---|---|
| 1 | `getRequests` עם כל הפרמטרים | `GET /api/requests` עם כל הפרמטרים בשמות שה-API מצפה להם |
| 2 | `getRequests` עם ערכים ריקים (`null`, `''`) | הפרמטרים הריקים לא נשלחים |
| 3 | `getSummary` | `GET /api/requests/summary`, והתשובה מוחזרת כמו שהיא |
| 4 | `getHistory(5)` | `GET /api/requests/5/history` |
| 5 | `updateStatus` | `PATCH /api/requests/5/status` עם `status`, `rowVersion`, `changedBy` בגוף |
| 6 | `updateStatus` שמקבל 409 | השגיאה מגיעה למי שקרא, עם `currentRequest` בגוף |
| 7 | `bulkUpdateStatus` | `POST /api/requests/bulk-status` עם הגוף שנשלח |

| | תוצאה צפויה | תוצאה בפועל |
|---|---|---|
| `ng test` | כל הבדיקות עוברות | ✅ 9 מתוך 9 עברו: 7 של השירות ו-2 של רכיב הפתיחה |

## בדיקות ידניות
| # | בדיקה | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | `ng build` | בלי שגיאות | ✅ בלי שגיאות ואזהרות. גודל ראשוני 212.6kB (57.7kB דחוס) |
| 2 | `ng serve` כשה-API פועל, ואז `GET http://localhost:4200/api/requests/summary` | 200 דרך ה-Proxy, אותו גוף כמו מה-API ישירות | ✅ 200, גוף זהה לקריאה ישירה ל-`localhost:5026` |
| 3 | `GET http://localhost:4200/api/requests?pageSize=2` | שתי פניות, שמות השדות תואמים ל-`RequestDto` במודל | ✅ `items, page, pageSize, totalCount, totalPages`. בכל פנייה 9 השדות של `RequestDto`, וערכי Enum כשמות (`New`, `Low`) |
| 4 | פתיחת `http://localhost:4200` | מסך הפתיחה מוצג, בלי שגיאות ב-Console | ✅ הכותרת מוצגת, Console ריק |
| 5 | `git status` | `node_modules`, `dist` ו-`.angular` לא מופיעים | ✅ לא מופיעים |
| 6 | `dotnet build` | 0 אזהרות, 0 שגיאות | ✅ 0 אזהרות, 0 שגיאות |
| 7 | שגיאה דרך ה-Proxy: `GET /api/requests/999999999/history` | 404 עם ProblemDetails, כולל `traceId` | ✅ 404, `title`, `detail` ו-`traceId` |

הבדיקות לא משנות נתונים.
