# D1 – תוכנית בדיקות

**סטטוס:** הושלם

## בדיקות אוטומטיות
המשימה משנה רק את הגדרות ה-Pipeline ב-`Program.cs` ואת הגדרות הלוג. בדיקה אוטומטית שלהן דורשת הרצה של ה-API בתוך הבדיקה (`WebApplicationFactory`), שתוקם ב-F1. עד אז הבדיקות ידניות, וכל 73 הבדיקות הקיימות צריכות להמשיך לעבור.

## בדיקות ידניות מול ה-API
| # | בדיקה | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | `GET /nope` | `404` עם `ProblemDetails` | ✅ `404`, `application/problem+json` עם `title: Not Found` ו-`traceId` |
| 2 | `GET /requests/abc/history` | `404` עם `ProblemDetails` | ✅ `404` עם `ProblemDetails` ו-`traceId` |
| 3 | `DELETE /requests/1/history` | `405` עם `ProblemDetails` | ✅ `405`, `title: Method Not Allowed` |
| 4 | `PATCH` עם `"status": "Unknown"` | `400`, שגיאה על `$.status` בלי שמות טיפוסים, ובלי שגיאה על `input` | ✅ `400` עם שגיאה אחת: `$.status: The input was not valid.` |
| 5 | `PATCH` עם JSON שבור | `400` בלי הודעת ה-Parser ובלי שגיאה על `input` | ✅ `400` עם שגיאה אחת: `$.status: The input was not valid.` |
| 6 | `PATCH` עם גוף ריק | `400` עם השגיאה על הגוף הריק בלבד | ✅ `400` עם `A non-empty request body is required.` בלבד |
| 7 | Bulk עם `"id": "a"` | `400`, שגיאה על `$.items[0].id` בלי שמות טיפוסים | ✅ `400` עם `$.items[0].id: The input was not valid.` |
| 8 | תשובות קיימות: `404` לפנייה שלא קיימת (היסטוריה ועדכון), `400` לפרמטרי שליפה ולגוף לא תקין, `409`, `415` ושליפה רגילה | ללא שינוי | ✅ כל התשובות זהות למצב שלפני השינוי, כולל `title` ו-`detail` של ה-`404`, ו-`200` לשליפה |
| 9 | בסיס נתונים לא זמין (מחרוזת חיבור לבסיס שלא קיים), ב-Development וב-Production | `500` עם `ProblemDetails` ו-`traceId`, בלי פרטי החריגה. החריגה בלוג של השרת עם אותו `traceId` | ✅ בשתי הסביבות: `500` עם `title: An error occurred while processing your request.` ו-`traceId` בלבד. בלוג: `fail` של `ExceptionHandlerMiddleware` עם החריגה המלאה ועם אותו `TraceId` |
| 10 | הלקוח מבטל בקשת שליפה איטית באמצעה | אין רישום שגיאה (`fail`) בלוג | ✅ 3 בקשות חיפוש (כ-0.8 שניות כל אחת) בוטלו אחרי 0.15 שניות. בכל אחת רצה רק שאילתת ה-`COUNT`, שאילתת הדף לא נשלחה לבסיס הנתונים, ואין אף שורת `fail` בלוג |
| 11 | `dotnet build` | 0 אזהרות, 0 שגיאות | ✅ 0 אזהרות, 0 שגיאות |
| 12 | `dotnet test` (מורץ על ידי המפתחת) | כל הבדיקות עוברות | ✅ 73 מתוך 73 עברו |

הבדיקות אינן משנות נתונים: בדיקת ה-`409` נשלחה עם `rowVersion` ישן ולא עדכנה דבר.
