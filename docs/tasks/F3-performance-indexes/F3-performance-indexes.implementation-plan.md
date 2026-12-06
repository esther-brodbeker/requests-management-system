# F3 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| קובץ | שינוי |
|---|---|
| `docs/performance/measure-indexes.sql` (חדש) | לכל תרחיש: השבתת האינדקס, הרצת השאילתה עם `STATISTICS IO/TIME` ו-`STATISTICS XML`, בנייה מחדש, והרצה שוב |
| `docs/performance/plans/*.sqlplan` (חדש) | ה-Execution Plan של כל תרחיש, לפני ואחרי |
| `docs/performance/README.md` (חדש) | התוצאות והניתוח |
| `docs/database-design.md` | פרק האינדקסים: המצב הסופי, סיבה מדויקת לכל אינדקס, והפניה למדידות |

**ללא שינוי בקוד ובסכמה.** אם מדידה תראה שאינדקס לא בשימוש, ההסרה שלו תוצע בנפרד, עם Migration.

## איך נלכדות השאילתות
ה-API מופעל בסביבת Development, שבה EF Core כותב ללוג כל פקודת SQL עם הפרמטרים. אחרי קריאה לכל תרחיש דרך `curl`, השאילתה מהלוג מועתקת לסקריפט כ-`sp_executesql` עם אותם פרמטרים. כך המדידה היא של מה שה-API באמת מריץ, כולל הספירה (`COUNT`) והשאילתה של הדף, שתיהן בכל בקשה.

## מבנה הסקריפט
כל תרחיש מוגדר פעם אחת כפרוצדורה זמנית (`#...`) שמכילה את השאילתות של ה-API, כך שלפני ואחרי רצות בדיוק אותן פקודות:
```sql
CREATE OR ALTER PROCEDURE #ListByStatus AS
BEGIN
    EXEC sp_executesql N'<the COUNT EF Core sent>', N'@status tinyint', @status = 2;
    EXEC sp_executesql N'<the page query EF Core sent>', N'@status tinyint', @status = 2;
END
GO

ALTER INDEX IX_Requests_Status_CreatedAt ON dbo.Requests DISABLE;                    -- before
GO
SET STATISTICS XML ON; EXEC #ListByStatus; SET STATISTICS XML OFF;                    -- the plan
GO
SET STATISTICS IO, TIME ON; EXEC #ListByStatus; SET STATISTICS IO, TIME OFF;          -- reads and time
GO 5
ALTER INDEX IX_Requests_Status_CreatedAt ON dbo.Requests REBUILD;                     -- after, the same steps
```
- ה-Plan נשמר בהרצה נפרדת, כי `STATISTICS XML` מוסיף זמן להרצה. `GO 5` מריץ את המדידה חמש פעמים.
- `DISABLE` משאיר את הגדרת האינדקס ומפסיק את השימוש בו. `REBUILD` בונה אותו מחדש מהנתונים. הנתונים בטבלה לא משתנים.
- בסוף הסקריפט בדיקה שכל האינדקסים פעילים (`sys.indexes.is_disabled`). אם הסקריפט נעצר באמצע, אותו `REBUILD` מחזיר את האינדקס.
- ה-XML של כל Plan נשמר לקובץ `.sqlplan`.

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **השבתת אינדקס ולא מחיקה** | לא משנה את הסכמה ולא את היסטוריית ה-Migrations, ו-`REBUILD` מחזיר בדיוק את אותו אינדקס | `DROP INDEX` ויצירה מחדש: שינוי סכמה מחוץ ל-Migrations (RULES.md §6) |
| **logical reads כמדד העיקרי** | קבוע בין הרצות ולא מושפע מעומס במחשב, ולכן ההשוואה הוגנת | זמן בלבד: משתנה בין הרצות, במיוחד ב-LocalDB |
| **השאילתות מהלוג של EF Core** | מודדים את מה שה-API מריץ, ולא שאילתה שנכתבה ביד ועשויה להיות שונה | כתיבת SQL ידני "שקול" |
| **מדידה של כל האינדקסים, לא רק של שתי הפעולות** | RULES.md §6 דורש סיבה לכל אינדקס, וכל אינדקס מוסיף עלות לכל כתיבה | מדידה של שתי הפעולות בלבד |
