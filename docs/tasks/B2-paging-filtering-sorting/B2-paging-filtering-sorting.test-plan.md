# B2 – תוכנית בדיקות

**סטטוס:** הושלם

## בדיקות אוטומטיות
בדיקות Integration ל-Endpoint מול בסיס נתונים אמיתי ייכתבו ב-F1–F2, על תשתית הבדיקות שתוקם שם.

## בדיקות ידניות מול ה-API (בסיס נתונים עם 100,000 פניות)
| # | בקשה | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | `GET /requests` | 200, 20 פניות, `totalCount` 100,000, ממוינות מהחדשה לישנה | ✅ 200, 20 פניות, `totalCount` 100,000, `totalPages` 5,000, סדר יורד לפי `CreatedAt` |
| 2 | `?page=2&pageSize=5` | 5 פניות שונות מהדף הראשון | ✅ 5 פניות, אין חפיפה עם הדף הראשון |
| 3 | `?status=Waiting` | כל הפניות בסטטוס Waiting, `totalCount` 14,994 | ✅ `totalCount` 14,994, כל הפניות בסטטוס Waiting |
| 4 | `?status=InProgress&priority=High&assignedTo=...` | כל התנאים מתקיימים בכל פנייה | ✅ 203 פניות, 0 חריגות |
| 5 | `?organizationName=...` | רק הארגון המבוקש | ✅ 173 פניות, 0 חריגות |
| 6 | `?createdFrom=2026-01-01T00:00:00Z&createdTo=2026-01-31T23:59:59Z` | כל התאריכים בטווח | ✅ 4,199 פניות, 0 מחוץ לטווח |
| 7 | `?sortBy=Priority&sortDirection=Asc` | Low תחילה, ובתוך כל עדיפות לפי Id | ✅ עמוד ראשון: Low עם Id 1–5; עמוד אחרון: High |
| 8 | `?sortBy=Title&sortDirection=Desc` | סדר כותרות יורד | ✅ 100 כותרות בסדר יורד |
| 9 | `?page=99999` | 200 עם רשימה ריקה ו-`totalCount` נכון | ✅ 200, רשימה ריקה, `totalCount` 100,000 |
| 10 | `?pageSize=500` | 400 עם שגיאה על `PageSize` | ✅ 400: `PageSize` must be between 1 and 100 |
| 11 | `?status=Unknown` | 400 עם שגיאה על `status` | ✅ 400: The value 'Unknown' is not valid for Status |
| 12 | `?createdFrom=2026-06-01&createdTo=2026-01-01` | 400 עם שגיאה על טווח התאריכים | ✅ 400, `ValidationProblemDetails` (RFC 9110) עם שגיאה על `CreatedFrom` ו-`CreatedTo` |
| 13 | JSON התשובה | Status כשם, תאריכים עם `Z`, `rowVersion` כ-Base64 | ✅ `"status":"New"`, `"createdAt":"2026-11-29T23:54:49Z"`, `"rowVersion":"AAAAAAAAkX4="` |
| 14 | ה-SQL שנוצר (לוג EF Core) | `WHERE`, `ORDER BY`, `OFFSET/FETCH`, רק עמודות ה-DTO | ✅ ראו דוגמה למטה |
| 15 | זמן תגובה לבקשות 1, 3 ו-7 | נמדד ומתועד, כבסיס להשוואה ב-F3 | ✅ ראו טבלת זמנים |
| 16 | זמן תגובה בעמוד הראשון לעומת העמוד האחרון (`page=5000`) | נמדד ומתועד, כבסיס להשוואה ב-F3 | ✅ ראו טבלת זמנים |
| 17 | `dotnet test` (מורץ על ידי המפתחת) | כל הבדיקות עוברות | ✅ 12 מתוך 12 עברו, 0 נכשלו |

## ה-SQL שנוצר (בדיקה 14)
סינון משולב (בדיקה 4). כל הערכים נשלחים כפרמטרים, והמיון והחלוקה לעמודים מתבצעים בשרת:
```sql
SELECT COUNT(*)
FROM [Requests] AS [r]
WHERE [r].[Status] = @status AND [r].[Priority] = @priority AND [r].[AssignedTo] = @assignedTo

SELECT [r].[Id], [r].[Title], [r].[OrganizationName], [r].[Status], [r].[Priority],
       [r].[AssignedTo], [r].[CreatedAt], [r].[UpdatedAt], [r].[RowVersion]
FROM [Requests] AS [r]
WHERE [r].[Status] = @status AND [r].[Priority] = @priority AND [r].[AssignedTo] = @assignedTo
ORDER BY ...
OFFSET @p ROWS FETCH NEXT @p4 ROWS ONLY
```
ברירת המחדל: `ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY`.

## זמני תגובה (בדיקות 15–16)
LocalDB על מחשב פיתוח, 100,000 פניות, הזמן הטוב מתוך 3 הרצות חמות, כולל ספירה ושליפת עמוד:

| בקשה | זמן |
|---|---|
| ברירת מחדל (עמוד 1, `CreatedAt` יורד) | 31ms |
| `status=Waiting` | 32ms |
| `sortBy=Priority&sortDirection=Asc` | 105ms |
| `sortBy=Title` | 348ms |
| `page=5000` (העמוד האחרון) | 184ms |

מיון לפי `Title` הוא האיטי ביותר, כי אין עליו אינדקס. המדידות משמשות בסיס להשוואה ב-F3.
