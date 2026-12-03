# A3 – תוכנית מימוש

**סטטוס:** הושלם

## חבילות (אושרו לפני ההתקנה)
| חבילה | גרסה | פרויקט | למה |
|---|---|---|---|
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.15 | Infrastructure | ספק SQL Server ל-EF Core |
| Microsoft.EntityFrameworkCore.Design | 10.0.15 | Api | נדרש ליצירת Migrations |
| dotnet-ef (local tool) | 10.0.15 | `dotnet-tools.json` | הפקודה `dotnet ef`, בגרסה קבועה לכל מי שמריץ |

10.0.15 היא הגרסה היציבה האחרונה של EF Core 10, שמתאים ל-.NET 10.

## קבצים
| קובץ | תוכן |
|---|---|
| `src/Domain/Enums/RequestStatus.cs`, `RequestPriority.cs` | Enums עם `: byte` |
| `src/Domain/Entities/Request.cs`, `StatusHistory.cs` | Entities |
| `src/Infrastructure/Persistence/AppDbContext.cs` | הגדרות Fluent API ואינדקסים |
| `src/Infrastructure/DependencyInjection.cs` | `AddInfrastructure()` |
| `src/Infrastructure/Persistence/Migrations/*_InitialCreate.cs` | Migration ראשון |
| `src/Api/Program.cs` | קריאה ל-`AddInfrastructure` |
| `src/Api/appsettings.Development.json` | connection string ל-LocalDB |

## החלטות
- **Fluent API ולא Attributes:** Domain נשאר נקי מתלות ב-EF Core.
- **Enum עם `: byte`:** EF ממפה אותו ל-`tinyint` בלי הגדרה נוספת.
- **`Restrict` במחיקת פנייה:** ברירת המחדל של EF היא Cascade, כלומר מחיקת פנייה מוחקת את ההיסטוריה שלה. בטבלת Audit זה לא רצוי, ולכן מחיקת פנייה עם היסטוריה תיכשל.
- **connection string ב-`appsettings.Development.json`:** LocalDB עם `Trusted_Connection` (הרשאות Windows), ללא סיסמה, ולכן אין בו סוד. בסביבה אחרת מגדירים אותו במשתנה סביבה.
- **שגיאה ברורה בהיעדר connection string:** `Program.cs` זורק `InvalidOperationException` עם שם המפתח החסר.

## הערה להמשך (B1)
EF מחזיר `DateTime` עם `Kind = Unspecified`. בלי טיפול, ה-JSON יישלח בלי `Z` והלקוח עלול לפרש את השעה כשעה מקומית.
