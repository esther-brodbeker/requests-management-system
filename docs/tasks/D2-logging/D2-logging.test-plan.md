# D2 – תוכנית בדיקות

**סטטוס:** הושלם

## בדיקות אוטומטיות
המשימה מוסיפה רישום בלוג בלבד, בלי שינוי בהתנהגות. השירותים נוצרים דרך DI, ולכן הבדיקות הקיימות לא משתנות. בדיקה אוטומטית של תוכן הלוג דורשת הרצה של ה-API בתוך הבדיקה (`WebApplicationFactory`, F1), ולכן הבדיקות כאן ידניות. כל 73 הבדיקות הקיימות צריכות להמשיך לעבור.

## בדיקות ידניות מול ה-API (הלוג נקרא מהקונסולה)
בדיקות 1–8 רצו בסביבת Development, ובדיקות 9–10 ב-Production. בכל הבדיקות `changedBy` היה `D2SecretUser` וטקסט החיפוש היה `D2SecretSearch`, כדי לחפש אותם בלוג בסיום.

| # | בדיקה | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | `GET /requests?search=...` | שורת `HttpLogging` עם Method, Path, StatusCode ו-Duration. בלי Query String ובלי כותרות | ✅ `Method: GET`, `Path: /requests`, `StatusCode: 200`, `Duration: 1375.2787`. אין Query String ואין כותרות |
| 2 | `PATCH` תקין | `Request {id} status changed from X to Y` ברמת Information, עם `TraceId` | ✅ `Request 13 status changed from InProgress to Completed`, עם `TraceId` ו-`RequestPath` |
| 3 | `PATCH` עם `rowVersion` ישן | `rejected: Conflict` | ✅ `Status update of request 14 to Completed rejected: Conflict` |
| 4 | `PATCH` עם מעבר לא מותר | `rejected: InvalidTransition` | ✅ `Status update of request 8 to Completed rejected: InvalidTransition` |
| 5 | `PATCH` לפנייה שלא קיימת | `rejected: NotFound` | ✅ `Status update of request 999999999 to Completed rejected: NotFound` |
| 6 | Bulk עם פניות תקינות ופניות שנכשלות | שורת סיכום אחת עם Total, Succeeded, Failed ו-ElapsedMs | ✅ `Bulk status update to Completed: 5 requests, 2 updated, 3 failed in 122 ms`, בלי שורה לכל פנייה |
| 7 | מרוץ בזמן השמירה (Single ו-Bulk) | שורת Warning על הפסד במרוץ | ✅ Single: 10 בקשות מקבילות לכל אחת מ-5 פניות. בכל פנייה אחת הצליחה, ו-10 שורות `warn` של `lost a concurrency race` נרשמו על פניות 30, 31, 36 ו-37. Bulk: 5 בקשות מקבילות עם אותן 50 פניות. אחת עדכנה 50, וב-4 האחרות נרשם `warn`: `50 requests lost a concurrency race and were removed from the save`, ואחריו סיכום `0 updated, 50 failed` |
| 8 | חיפוש בלוג אחרי כל הבדיקות | אין `changedBy`, `rowVersion`, טקסט החיפוש או מחרוזת החיבור | ✅ 0 הופעות של `D2SecretUser`, `D2SecretSearch`, `search=`, `changedBy`, `rowVersion` ו-`Trusted_Connection`. אין בלוג אף ערך `rowVersion` בקידוד base64 |
| 9 | הרצה ב-Production | אין שורות `Executed DbCommand`, ויש שורות `HttpLogging` | ✅ 0 שורות `Executed DbCommand` (ב-Development: 106). 3 שורות `HttpLogging` עם `StatusCode` של 200, 200 ו-404. טקסט החיפוש לא בלוג |
| 10 | שגיאה לא צפויה ב-Production (מחרוזת חיבור לבסיס שלא קיים) | שורת `HttpLogging` עם הקוד הסופי `500`, והחריגה בלוג | ✅ התשובה `500`. בלוג: `fail` של `ExceptionHandlerMiddleware` עם החריגה, ושורת `HttpLogging` עם `StatusCode: 500`. אין מחרוזת חיבור או סיסמה בלוג |
| 11 | תשובות ה-API בבדיקות 1–7 | זהות למצב שלפני השינוי | ✅ `200`, `409`, `400`, `404`, ו-`200` ל-Bulk עם `succeeded: 2, failed: 3`. במרוץ: `200` אחד ו-`409` לשאר |
| 12 | `dotnet build` | 0 אזהרות, 0 שגיאות | ✅ 0 אזהרות, 0 שגיאות |
| 13 | `dotnet test` (מורץ על ידי המפתחת) | כל הבדיקות עוברות | ✅ 73 מתוך 73 עברו |

הבדיקות שמשנות סטטוס החזירו את הנתונים למצבם המקורי בסיום: 58 פניות הוחזרו לסטטוס ול-`UpdatedAt` של רשומת ההיסטוריה האחרונה שלהן, רשומות ה-StatusHistory שנוספו נמחקו, ומונה הזהות הוחזר ל-172330. בדיקה בסיום: אין פנייה שהסטטוס או ה-`UpdatedAt` שלה שונים מרשומת ההיסטוריה האחרונה.
