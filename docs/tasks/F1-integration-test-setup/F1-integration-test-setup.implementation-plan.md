# F1 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| שכבה | קובץ | שינוי |
|---|---|---|
| Tests | `Api.Tests.csproj` | החבילה `Microsoft.AspNetCore.Mvc.Testing` |
| Tests | `Integration/ApiFactory.cs` (חדש) | מריץ את ה-API בזיכרון מול בסיס הנתונים של הבדיקות. יוצר אותו בתחילת הריצה ומוחק בסופה |
| Tests | `Integration/IntegrationTestCollection.cs` (חדש) | אוסף xUnit אחד: Factory משותף, ובדיקות שרצות בזו אחר זו |
| Tests | `Integration/IntegrationTestBase.cs` (חדש) | איפוס הנתונים לפני כל בדיקה, הוספת פניות, וקריאה מבסיס הנתונים |
| Tests | בדיקה ראשונה מול התשתית | שליפה של פניות שנשמרו ב-SQL Server. בדיקות התרחישים של F2 (`RequestQueryTests` ואחרות) מכסות אותה |

קוד ה-API לא משתנה. ב-.NET 10 המחלקה `Program` שנוצרת מ-`Program.cs` כבר נגישה לבדיקות, בלי `public partial class Program`.

## חבילה חדשה (דורשת אישור)
**`Microsoft.AspNetCore.Mvc.Testing`** (Microsoft, בגרסה התואמת ל-.NET 10). מספקת את `WebApplicationFactory<Program>`: מפעילה את ה-API האמיתי, עם אותו `Program.cs`, אותו DI ואותו Middleware, בתוך תהליך הבדיקה, ונותנת `HttpClient` שפונה אליו בלי פורט ובלי רשת. זו הדרך המקובלת ב-ASP.NET Core לבדיקות Integration. בלעדיה היה צריך להפעיל את ה-API כתהליך נפרד ולנהל פורטים.

## `ApiFactory`
```csharp
// Runs the real API in memory against a separate test database.
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly string ConnectionString =
        Environment.GetEnvironmentVariable("REQUESTS_TEST_CONNECTION")
        ?? "Server=(localdb)\\MSSQLLocalDB;Database=RequestsManagement_Tests;Trusted_Connection=True;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");   // no OpenAPI, no SQL command logging
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
    }

    public async Task InitializeAsync()       // once per test run
    {
        await using var db = CreateDbContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();      // the same migrations as the real database
    }

    public new async Task DisposeAsync() { /* EnsureDeletedAsync, then base.DisposeAsync */ }
}
```
- `UseSetting` מחליף את מחרוזת החיבור לפני ש-`Program.cs` קורא אותה, כך שהקוד של ה-API לא משתנה.
- הסביבה `Testing`: אין `appsettings.Testing.json`, ולכן חלות רק ההגדרות הבסיסיות. לוג פקודות ה-SQL של Development לא מציף את פלט הבדיקות.

## `IntegrationTestBase`
```csharp
[Collection(IntegrationTestCollection.Name)]
[Trait("Category", "Integration")]
public abstract class IntegrationTestBase(ApiFactory factory) : IAsyncLifetime
{
    protected HttpClient Client { get; } = factory.CreateClient();

    // Before each test: empty tables (history first, for its foreign key) and no cached summary.
    public async Task InitializeAsync()
    {
        await using var db = factory.CreateDbContext();
        await db.StatusHistory.ExecuteDeleteAsync();
        await db.Requests.ExecuteDeleteAsync();
        factory.Services.GetRequiredService<RequestSummaryCache>().Invalidate();
    }

    // Saves requests through EF Core, so SQL Server sets their RowVersion.
    protected async Task<List<Request>> AddRequestsAsync(params Request[] requests) { ... }

    // Reads the state saved in the database, to check what a call changed.
    protected async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query) { ... }
}
```

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **SQL Server אמיתי (LocalDB)** | ה-`RowVersion`, הטרנזקציות, ה-`LIKE` עם `ESCAPE` והתרגום ל-SQL הם בדיוק מה שצריך לבדוק. LocalDB כבר מותקן עם SQL Server Express וכלי הפיתוח | **EF Core InMemory:** לא מנהל `RowVersion` ולא טרנזקציות, ולכן בדיקת Concurrency עליו לא מוכיחה דבר. **SQLite:** מנוע אחר, עם תרגום SQL אחר. **Testcontainers:** SQL Server ב-Docker, מתאים ל-CI, אבל מחייב Docker אצל כל מי שמריץ |
| **בסיס נתונים נפרד, נוצר ונמחק בכל ריצה** | הבדיקות לא נוגעות בנתוני הפיתוח, ותמיד מתחילות מאותה סכמה. ה-Migrations עצמם נבדקים בכל ריצה | שימוש בבסיס הנתונים של הפיתוח: הבדיקות היו משנות אותו ותלויות בו |
| **איפוס לפני כל בדיקה, ונתונים קטנים שהבדיקה יוצרת** | כל בדיקה עצמאית, והתוצאה הצפויה ידועה מראש (למשל 3 פניות, לא 100,000) | טרנזקציה שמתבטלת בסוף בדיקה: לא עובדת כשה-API פותח DbContext משלו בכל בקשה |
| **באותו פרויקט בדיקות, עם `Trait`** | פרויקט אחד, פקודה אחת (`dotnet test`) מריצה הכול, ואפשר לסנן | פרויקט נפרד `Api.IntegrationTests`: עוד פרויקט לתחזק, בלי תועלת בגודל הזה |
| **ביטול ה-Cache באיפוס** | ה-Factory משותף לכל הבדיקות, וה-Cache הוא Singleton. בלי ביטול, בדיקה הייתה יכולה לקבל סיכום של בדיקה קודמת | Factory חדש לכל בדיקה: הפעלה מחדש של ה-API בכל בדיקה, איטי |
| **בלי איפוס מונה המזהים** | הבדיקות משתמשות במזהים ש-SQL Server נתן לפניות שהן הוסיפו, ולא במספרים קבועים. `ExecuteDelete` של EF Core מספיק, בלי SQL ידני | `DBCC CHECKIDENT` אחרי כל מחיקה: SQL ידני, ובטבלה שלא הוכנסו אליה שורות מעולם המזהה הראשון הוא 0 ולא 1 |
