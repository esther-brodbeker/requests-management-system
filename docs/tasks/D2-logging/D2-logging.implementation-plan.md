# D2 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| שכבה | קובץ | שינוי |
|---|---|---|
| Infrastructure | `Requests/RequestCommandService.cs` | `ILogger<RequestCommandService>` בבנאי, ורישום בנקודות שבטבלה |
| Api | `Program.cs` | `AddHttpLogging` ו-`UseHttpLogging`: שורה אחת לכל בקשה, עם שדות מוגדרים בלבד |
| Api | `appsettings.json` | `Microsoft.AspNetCore.HttpLogging` ברמת Information, ופקודות SQL של EF Core ברמת Warning |
| Api | `appsettings.Development.json` | פקודות SQL של EF Core ברמת Information, לעבודת פיתוח |

**ללא חבילות חדשות.** `ILogger` ו-`HttpLogging` הם חלק מ-.NET ו-ASP.NET Core.

## השינוי

### לוג בקשות HTTP (`Program.cs`)
```csharp
// One log line per request: method, path, status code and duration.
// Headers, query string and bodies are not logged: they may contain personal data.
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestMethod | HttpLoggingFields.RequestPath
        | HttpLoggingFields.ResponseStatusCode | HttpLoggingFields.Duration;
    options.CombineLogs = true;
});
...
app.UseHttpLogging();   // first in the pipeline, so it logs the final status code, including a 500 from the exception handler
app.UseExceptionHandler();
```

### לוג בשירות העדכון (`RequestCommandService.cs`)
```csharp
public class RequestCommandService(AppDbContext dbContext, ILogger<RequestCommandService> logger)

// Single update
logger.LogInformation("Request {RequestId} status changed from {OldStatus} to {NewStatus}", id, oldStatus, newStatus);
logger.LogInformation("Status update of request {RequestId} to {NewStatus} rejected: {Outcome}", id, newStatus, outcome);
logger.LogWarning("Status update of request {RequestId} lost a concurrency race: another update was saved first", id);

// Bulk
logger.LogWarning("Bulk status update: {LostRaceCount} requests lost a concurrency race and were removed from the save", count);
logger.LogInformation(
    "Bulk status update to {NewStatus}: {Total} requests, {Succeeded} updated, {Failed} failed in {ElapsedMs} ms",
    ...);
```
ב-Bulk לא נרשמת שורה לכל פנייה שנדחתה: עד 100 שורות לבקשה אחת יוצרות רעש. הסיכום מספיק, והפירוט נמצא בתשובה ללקוח.

### רמות הלוג (`appsettings.json`)
```json
"LogLevel": {
  "Default": "Information",
  "Microsoft.AspNetCore": "Warning",
  "Microsoft.AspNetCore.HttpLogging": "Information",
  "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
}
```
ב-`appsettings.Development.json`: `"Microsoft.EntityFrameworkCore.Database.Command": "Information"`.

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **הודעות תבנית עם שדות בשם** (`{RequestId}`) | הלוג מובנה: אפשר לסנן לפי שדה. אותו סגנון כמו ב-`DatabaseSeeder` | שרשור מחרוזות (`$"..."`): השדות הופכים לטקסט, ואי אפשר לסנן לפיהם |
| **`HttpLogging` המובנה, עם רשימת שדות סגורה** | שורה אחת לבקשה עם זמן וקוד, בלי קוד משלנו. רק השדות שנבחרו נרשמים | Middleware משלנו: קוד נוסף. Serilog: חבילה חיצונית |
| **Rejected ברמת Information, מרוץ ברמת Warning** | 404, 409 ו-400 הם תשובות צפויות ללקוח. מרוץ בזמן השמירה הוא נדיר, ושווה תשומת לב אם הוא חוזר | Warning לכל דחייה: מציף את הלוג במצבים רגילים |
| **מזהים וסטטוסים בלבד** | מספיקים לאיתור הפנייה בבסיס הנתונים, בלי מידע אישי | רישום `changedBy`: מידע אישי בלוג |
| **SQL ברמת Warning ב-Production** | פקודות שנכשלו עדיין נרשמות (ברמת Error). פקודות רגילות הן רעש | השארה ברמת Information: כמה שורות לכל בקשה |
| **`LogInformation` ולא `[LoggerMessage]`** | מספר קטן של נקודות לוג, קוד פשוט וקריא | Source Generator: יעיל יותר בעומס גבוה, אבל דורש מחלקה נוספת לכל הודעה |
