# B4 – תוכנית מימוש

**סטטוס:** הושלם

## זרימת בקשה
```
GET /requests/summary
  → RequestsController           (Api: מקבל ומחזיר, ללא לוגיקה)
  → IRequestQueryService         (Application: ממשק)
  → RequestQueryService          (Infrastructure: שתי שאילתות GROUP BY)
  → RequestSummaryDto.Create     (Application: השלמת ערכים חסרים וסדר קבוע)
```

## קבצים
| קובץ | תוכן |
|---|---|
| `src/Application/Requests/RequestSummaryDto.cs` (חדש) | `RequestSummaryDto`, `StatusCountDto`, `PriorityCountDto`, והפונקציה `Create` שבונה את הסיכום מתוצאות הספירה |
| `src/Application/Requests/IRequestQueryService.cs` | מתודה חדשה: `GetSummaryAsync(cancellationToken)` |
| `src/Infrastructure/Requests/RequestQueryService.cs` | מימוש: ספירה לפי Status וספירה לפי Priority |
| `src/Api/Controllers/RequestsController.cs` | `GET /requests/summary` |
| `src/Api/Api.http` | דוגמת בקשה |
| `tests/Api.Tests/Requests/RequestSummaryDtoTests.cs` (חדש) | בדיקות יחידה ל-`Create` |

**ללא חבילות חדשות וללא Migration.**

## השאילתות
```csharp
var byStatus = await dbContext.Requests
    .GroupBy(r => r.Status)
    .Select(g => new { Status = g.Key, Count = g.Count() })
    .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);
```
ושאילתה זהה לפי `Priority`. כל אחת מתורגמת ל-`SELECT [Status], COUNT(*) ... GROUP BY [Status]`. `totalCount` מחושב כסכום הספירות לפי סטטוס, ללא שאילתה שלישית.

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **הסיכום על כלל הפניות, ללא פרמטרי סינון** | הסיכום מתאר את מצב המערכת. מפתח Cache יחיד וקבוע מאפשר Invalidation פשוט ב-D3 | קבלת אותם מסננים כמו ב-`GET /requests`: כל שילוב מסננים הוא מפתח Cache נפרד, ו-Invalidation לכל המפתחות מסובך |
| **שתי שאילתות `GROUP BY`** | כל שאילתה פשוטה, קריאה ומשתמשת באינדקס המתאים | שאילתה אחת עם `GROUPING SETS`: לא נתמכת ב-LINQ ודורשת SQL ידני |
| **השלמת ערכים חסרים ב-0 בצד השרת** | `GROUP BY` אינו מחזיר ערך שאין לו פניות. הלקוח מקבל תמיד את כל הערכים באותו סדר | השארת ההשלמה ללקוח: כל לקוח צריך לממש אותה מחדש |
| **`Create` כפונקציה ב-Application** | לוגיקה טהורה ללא בסיס נתונים, ולכן ניתנת לבדיקת יחידה | השלמה בתוך השירות ב-Infrastructure: קשה לבדוק בלי בסיס נתונים |
| **מתודה נוספת ב-`IRequestQueryService`** | הסיכום הוא שאילתת קריאה על אותה טבלה, באותו אחריות של השירות | שירות נפרד: ממשק ומחלקה נוספים ללא ערך נוסף |
| **מסלול קבוע `summary`** | מסלולים עם מזהה פנייה (C2 ואילך) מוגדרים כ-`{id:int}`, ולכן `summary` אינו מתפרש כמזהה ואין התנגשות | – |

## אינדקסים
| שאילתה | אינדקס |
|---|---|
| ספירה לפי Status | `IX_Requests_Status_CreatedAt`: `Status` הוא העמודה הראשונה באינדקס, ולכן SQL Server סורק אינדקס צר במקום את הטבלה |
| ספירה לפי Priority | אין אינדקס שמתחיל ב-`Priority`, ולכן נסרקת הטבלה. זמן התגובה נמדד (בדיקה 9), ומשמש בסיס להשוואה ב-F3 |

ב-D3 הסיכום נשמר ב-Cache, ולכן השאילתות ירוצו רק לאחר פקיעת התוקף או לאחר עדכון.
