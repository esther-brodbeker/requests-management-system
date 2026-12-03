# D1 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| שכבה | קובץ | שינוי |
|---|---|---|
| Api | `Program.cs` | רישום `ProblemDetails`, Middleware לשגיאות ולקודי סטטוס ללא גוף, והגדרת הודעות שגיאה של JSON |
| Api | `appsettings.json` | `Logging:Console:IncludeScopes`: כל שורת לוג של בקשה כוללת את ה-`TraceId`, כך שה-`traceId` שבתשובת `500` מוביל לחריגה בלוג |

**ללא חבילות חדשות.** כל הרכיבים הם חלק מ-ASP.NET Core.

## השינוי
```csharp
// Services
builder.Services.AddProblemDetails();

builder.Services.AddControllers(options =>
        // Every parameter and property that is required is marked [Required] explicitly.
        // Without this, a JSON error adds a second, confusing error on the parameter name ("input").
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // "The input was not valid." instead of messages with .NET type names and parser details.
        options.AllowInputFormatterExceptionMessages = false;
    });

// Pipeline, before the other middleware
app.UseExceptionHandler();   // unhandled exception -> 500 ProblemDetails, logged with the traceId
app.UseStatusCodePages();    // 404 / 405 without a body -> ProblemDetails
```

## איך זה עובד
1. **`AddProblemDetails`** רושם את `IProblemDetailsService`. ה-Middleware של שגיאות ושל קודי סטטוס משתמשים בו כדי לכתוב `ProblemDetails` עם `traceId`.
2. **`UseExceptionHandler`** תופס כל חריגה שלא טופלה, רושם אותה בלוג ומחזיר `500` כללי. הודעת החריגה לא נשלחת ללקוח, גם בסביבת Development.
   - כשהלקוח ביטל את הבקשה (`OperationCanceledException` עם `RequestAborted`), ה-Middleware לא רושם שגיאה ולא כותב תגובה. זה משלים את B5: הביטול עובר עד בסיס הנתונים, ולא נרשם כתקלה.
3. **`UseStatusCodePages`** מוסיף גוף `ProblemDetails` לתשובות שגיאה בלי גוף, כמו `404` לנתיב שלא קיים ו-`405`. תשובות שכבר יש להן גוף (כמו ה-`404` של פנייה שלא נמצאה) לא משתנות.
4. **`AllowInputFormatterExceptionMessages = false`** מחליף את הודעות ה-Parser בהודעה הכללית. השדה עדיין מצוין (`$.status`), ולכן הלקוח יודע מה לתקן.
5. **`IncludeScopes`** מוסיף לכל שורת לוג את פרטי הבקשה (`TraceId`, `RequestPath`). ה-`traceId` שבתשובה הוא אותו מזהה, ולכן אפשר למצוא את החריגה המלאה בלוג לפי מה שהלקוח קיבל.
6. **`SuppressImplicitRequiredAttributeForNonNullableReferenceTypes`** מבטל את השגיאה הכפולה `input`. כל השדות החובה ב-DTOs כבר מסומנים `[Required]` במפורש, ולכן ה-Validation לא משתנה.

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **Middleware המובנה של ASP.NET Core** | מטפל בכל המקרים בכמה שורות, כולל `traceId` וביטול בקשה. פחות קוד לתחזק | Middleware או `IExceptionHandler` משלנו: קוד נוסף שמשכפל את מה שכבר קיים |
| **אותה תשובת `500` בכל הסביבות** | אין חשיפת פרטים בטעות, גם אם השרת רץ בטעות כ-Development. בזמן פיתוח הפרטים זמינים בלוג | Developer Exception Page ב-Development: מציג Stack Trace ללקוח |
| **הודעה כללית לשגיאות JSON** | לא חושפת מבנה פנימי, ושם השדה מספיק לתיקון | הודעה מותאמת לכל סוג שגיאה: קוד נוסף בלי תועלת ממשית ללקוח |
| **`DbUpdateConcurrencyException` נשאר בשירות** | Conflict הוא מצב צפוי עם תשובה מפורטת (`409` עם הפנייה העדכנית), ולא שגיאה כללית | מיפוי חריגות ל-409 ב-Middleware: מאבד את הפנייה העדכנית שבתשובה |
