# F4 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| קובץ | שינוי |
|---|---|
| `src/Infrastructure/Requests/RequestQueryService.cs` | תנאי החיפוש: `LOWER` והשוואה בינארית |
| `tests/Api.Tests/Integration/RequestQueryTests.cs` | בדיקה חדשה: חיפוש באנגלית לא תלוי באותיות גדולות וקטנות |
| `docs/performance/measure-search.sql` (חדש) | מדידת החיפוש לפני ואחרי, עם ה-SQL ש-EF Core שולח |
| `docs/performance/plans/6-search.before.sqlplan`, `6-search.after.sqlplan` (חדש) | ה-Execution Plans |
| `docs/performance/README.md` | פרק "Bottleneck ושיפור" במקום "ממצאים לשיפור" |
| `docs/decisions.md` | החלטה 21 |

**ללא שינוי סכמה, ללא Migration וללא חבילה חדשה.**

## הקוד
```csharp
// Each character is compared by its code (binary), which is about 5 times faster than the
// database collation in a scan of every row. LOWER on both sides keeps English case-insensitive.
private const string BinaryCollation = "Latin1_General_100_BIN2";

var search = parameters.Search.Trim().ToLowerInvariant();
query = query.Where(r =>
    EF.Functions.Collate(r.Title.ToLower(), BinaryCollation).Contains(search) ||
    EF.Functions.Collate(r.OrganizationName.ToLower(), BinaryCollation).Contains(search));
```
EF Core מתרגם את זה ל:
```sql
WHERE LOWER([r].[Title]) COLLATE Latin1_General_100_BIN2 LIKE @search_contains ESCAPE N'\'
   OR LOWER([r].[OrganizationName]) COLLATE Latin1_General_100_BIN2 LIKE @search_contains ESCAPE N'\'
```
- החיפוש נשאר פרמטר, ו-EF Core ממשיך להוסיף ESCAPE ל-`%`, `_` ו-`[`.
- אאמת את התרגום מהלוג של Development לפני המדידה.

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **השוואה בינארית עם `LOWER`** | פי 4–5 מהר יותר במדידה, ואותן תוצאות, כולל אנגלית בלי תלות באותיות גדולות | `BIN2` בלבד: מהיר באותה מידה, אבל "ABC" לא היה מוצא "abc" |
| **Collation בשאילתה ולא בעמודה** | אין שינוי סכמה. המיון לפי Title והסינון המדויק לפי ארגון נשארים עם ה-Collation הרגיל | שינוי Collation של העמודות: Migration, ומשנה גם מיון והשוואות אחרות |
| **בלי אינדקס חדש** | `LIKE '%...%'` סורק את כל השורות בכל מקרה. אינדקס צר היה חוסך קריאת דפים, אבל העלות היא בהשוואה, לא בקריאה | אינדקס על Title ו-OrganizationName |
| **בלי Full-Text Search** | לא זמין ב-LocalDB, ומוצא מילים ולא חלקי מילה | Full-Text Index |

## מגבלה
`LOWER` של SQL Server ו-`ToLowerInvariant` של .NET יכולים להיות שונים במקרים נדירים של אותיות מיוחדות, למשל `İ` טורקית. בנתונים של המערכת, עברית ואנגלית, אין הבדל.
