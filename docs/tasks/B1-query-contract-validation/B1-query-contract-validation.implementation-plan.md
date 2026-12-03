# B1 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| קובץ | תוכן |
|---|---|
| `src/Application/Requests/RequestQueryParameters.cs` | פרמטרי השליפה עם כללי Validation |
| `src/Application/Requests/RequestSortField.cs`, `SortDirection.cs` | Enums למיון |
| `src/Application/Requests/RequestDto.cs` | מבנה הפנייה שיוצא מה-API |
| `src/Application/Common/PagedResult.cs` | עטיפה גנרית לדף תוצאות |
| `src/Application/Requests/RequestMappings.cs` | Projection יחיד מ-`Request` ל-`RequestDto` |
| `src/Infrastructure/Persistence/Converters/UtcDateTimeConverter.cs` | המרה שמסמנת כל `DateTime` שנקרא מבסיס הנתונים כ-UTC |
| `src/Infrastructure/Persistence/AppDbContext.cs` | החלת ההמרה על כל שדות `DateTime` (`ConfigureConventions`) |
| `src/Api/Program.cs` | המרת Enums לשמות ב-JSON |
| `tests/Api.Tests/Requests/RequestQueryParametersTests.cs` | בדיקות יחידה לכללי ה-Validation |
| `tests/Api.Tests/Persistence/UtcDateTimeConverterTests.cs` | בדיקת יחידה להמרת התאריכים |

**ללא חבילות חדשות.**

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **Validation עם DataAnnotations ו-`IValidatableObject`** | מובנה ב-.NET. עם `[ApiController]`, קלט לא תקין מחזיר 400 ב-`ValidationProblemDetails` אוטומטית, לפני שהקוד העסקי רץ | FluentValidation: גמיש יותר לכללים מורכבים, אך חבילה נוספת ללא צורך בהיקף הזה |
| **Mapping ידני כ-`Expression`** | `Select(RequestMappings.ToDto)` מתורגם ל-SQL ושולף רק את העמודות הדרושות. Mapping אחד, ללא שכפול | AutoMapper: חבילה נוספת והתנהגות פחות שקופה |
| **החוזה בשכבת Application** | ה-DTOs ופרמטרי השליפה אינם תלויים ב-ASP.NET או ב-EF Core, ולכן ה-Controller וה-Service משתמשים באותם טיפוסים | הגדרה ב-Api: הייתה גורמת לשכבת Application להיות תלויה ב-Api |
| **Enums כשמות ב-JSON** (`JsonStringEnumConverter`) | תשובה קריאה (`"InProgress"`) ויציבה גם אם סדר הערכים ישתנה | מספרים: קומפקטי, אך דורש מיפוי בצד הלקוח |
| **סימון תאריכים כ-UTC** (`ConfigureConventions`) | SQL Server אינו שומר את סוג התאריך, ו-EF מחזיר `Kind = Unspecified`. בלי הסימון ה-JSON נשלח בלי `Z`, והלקוח מפרש את השעה כמקומית | המרה ידנית בכל DTO: קל לשכוח ומשכפל קוד |
| **`PageSize` מקסימלי 100** | מגביל את עומס השאילתה ואת גודל התשובה | ללא הגבלה: לקוח יכול לבקש 100,000 רשומות בבקשה אחת |
| **`Page` מקסימלי `int.MaxValue / MaxPageSize` (21,474,836)** | השאילתה מדלגת על `(Page - 1) * PageSize` רשומות. המגבלה מבטיחה שהמכפלה נשארת בטווח של `int` לכל `PageSize` מותר, כך שמספר עמוד חריג מחזיר 400 ולא נכשל ב-SQL | `int.MaxValue`: מכפלה שחורגת מהטווח הופכת לשלילית, ו-SQL Server דוחה `OFFSET` שלילי |
| **ערך Enum לא מוכר מחזיר 400** | ה-Model Binding של ASP.NET דוחה ערכים שאינם בשמות ה-Enum, ו-`[EnumDataType]` דוחה מספרים מחוץ לטווח | – |

## שימוש בהמשך
- **B2:** ה-Controller מקבל `[FromQuery] RequestQueryParameters` ומחזיר `PagedResult<RequestDto>`.
- **C2 ו-E4:** `RowVersion` כ-Base64 נשלח חזרה בבקשת העדכון.
- **B2:** תאריך בפרמטר שאילתה עם הסיומת `Z` מומר ב-Model Binding לשעון המקומי של השרת. ב-B2 יש לנרמל את `CreatedFrom` ו-`CreatedTo` ל-UTC לפני ההשוואה בשאילתה.
