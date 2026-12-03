# D1 – טיפול גלובלי בשגיאות עם ProblemDetails

**סטטוס:** הושלם
**סעיף במבדק:** §10 | **תלות:** A1 | **מאמץ משוער:** 1.5 שעות

## מטרה
כל תשובת שגיאה של ה-API היא `ProblemDetails` (RFC 9457) באותו מבנה, עם קוד HTTP מדויק, בלי פרטים פנימיים של השרת.

## המצב לפני המשימה
| מקרה | תשובה לפני המשימה | הבעיה |
|---|---|---|
| שגיאה לא צפויה, למשל בסיס נתונים לא זמין | `500` עם גוף ריק | הלקוח לא מקבל מבנה אחיד ולא `traceId` לאיתור התקלה בלוג |
| נתיב שלא קיים, או מזהה לא מספרי בנתיב (`/requests/abc/history`) | `404` עם גוף ריק | אין `ProblemDetails` |
| פעולת HTTP לא נתמכת (`DELETE`) | `405` עם גוף ריק | אין `ProblemDetails` |
| ערך לא תקין בגוף JSON, למשל `"status": "Unknown"` | `400` עם ההודעה `could not be converted to System.Nullable`1[Domain.Enums.RequestStatus]` | חושף שמות טיפוסים פנימיים של .NET |
| JSON שבור | `400` עם הודעת ה-Parser (`Expected depth to be zero...`) | חושף פרטים פנימיים |
| כל שגיאת JSON, וגם גוף ריק | שגיאה נוספת `"input": "The input field is required."` | שגיאה כפולה ומבלבלת על שם הפרמטר בקוד |

תשובות שכבר תקינות ונשארות כפי שהן: `400` של Validation, `404` של פנייה שלא קיימת, `409` של Conflict, `400` של מעבר לא מותר ו-`415` לסוג תוכן לא נתמך.

## ההתנהגות אחרי השינוי
| מקרה | תשובה |
|---|---|
| שגיאה לא צפויה | `500` עם `ProblemDetails`: כותרת כללית ו-`traceId`. בלי הודעת החריגה ובלי Stack Trace, בכל סביבה. החריגה המלאה נרשמת בלוג של השרת עם אותו `traceId` |
| נתיב שלא קיים, מזהה לא מספרי בנתיב | `404` עם `ProblemDetails` |
| פעולת HTTP לא נתמכת | `405` עם `ProblemDetails` |
| ערך לא תקין או JSON שבור | `400` עם `ValidationProblemDetails`. השגיאה מצוינת לפי השדה (`$.status`) עם ההודעה הכללית `The input was not valid.` |
| גוף ריק | `400` עם השגיאה `A non-empty request body is required.` בלבד |
| הלקוח ביטל את הבקשה באמצעה | התגובה לא נשלחת, ואין רישום של שגיאה בלוג |

דוגמה ל-`500`:
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An error occurred while processing your request.",
  "status": 500,
  "traceId": "00-7dd23659b7ebff27f432c349b47477ce-62ee41269aa976d4-00"
}
```

## לא נכלל
- Logging מעבר למה ש-ASP.NET Core רושם על שגיאה לא צפויה (D2).
- בדיקות Integration אוטומטיות של ה-Pipeline (F1, F2).
- הודעות שגיאה בעברית: ההודעות באנגלית, כמו בשאר ה-API.

## קריטריוני קבלה
- כל המקרים בטבלה מחזירים `ProblemDetails` עם הקוד הנכון.
- אין שמות טיפוסים, הודעות חריגה או Stack Trace באף תשובה.
- התשובות הקיימות (400, 404, 409) לא משתנות.
- `dotnet build` ו-`dotnet test` עוברים.
