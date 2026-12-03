# C1 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| קובץ | תוכן |
|---|---|
| `src/Domain/Requests/RequestStatusTransitions.cs` (חדש) | טבלת המעברים, `IsAllowed` ו-`AllowedFrom` |
| `src/Infrastructure/Persistence/Seeding/SeedDataGenerator.cs` | הערה שמפנה לכללים. המסלולים עצמם כבר תואמים אותם |
| `tests/Api.Tests/Domain/RequestStatusTransitionsTests.cs` (חדש) | בדיקות יחידה לכל הצירופים, לסטטוס לא מוגדר ולשלמות המודל, ובדיקה שנתוני הבדיקה עומדים בכללים |

**ללא חבילות חדשות וללא Migration.**

## המימוש
```csharp
public static class RequestStatusTransitions
{
    private static readonly Dictionary<RequestStatus, IReadOnlyList<RequestStatus>> Allowed = new()
    {
        [RequestStatus.New] = [RequestStatus.InProgress],
        [RequestStatus.InProgress] = [RequestStatus.Waiting, RequestStatus.Completed],
        [RequestStatus.Waiting] = [RequestStatus.InProgress],
        [RequestStatus.Completed] = []
    };

    public static bool IsAllowed(RequestStatus from, RequestStatus to) => AllowedFrom(from).Contains(to);

    public static IReadOnlyList<RequestStatus> AllowedFrom(RequestStatus from) =>
        Allowed.TryGetValue(from, out var targets) ? targets : [];
}
```

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **טבלת מעברים ב-Domain** | חוק עסקי שאינו תלוי ב-HTTP או בבסיס הנתונים. מקום אחד שכל השכבות משתמשות בו, ונבדק בבדיקות יחידה בלי תשתית | בדיקה ב-Controller או בשירות: חוק עסקי בשכבה הלא נכונה, ומשוכפל בין C2 ל-C4 |
| **טבלה סטטית** | ארבעה סטטוסים וארבעה מעברים. טבלה קריאה במבט אחד, ושינוי כלל הוא שינוי שורה | State Machine או ספרייה ייעודית: מורכבות שאינה נדרשת (Over-Engineering) |
| **Completed הוא מצב סופי** | פנייה שהסתיימה נשארת סגורה, וההיסטוריה שלה ברורה. נתוני הבדיקה אינם כוללים פתיחה מחדש | Completed → InProgress (פתיחה מחדש): אפשרי בהוספת שורה אחת לטבלה, אם יידרש |
| **מעבר לאותו סטטוס נדחה** | אינו משנה דבר ואינו צריך ליצור רשומת היסטוריה | התעלמות שקטה (200 בלי שינוי): מסתיר מהלקוח שהבקשה לא עשתה דבר |
| **בדיקה שנתוני הבדיקה עומדים בכללים** | מבטיחה שהנתונים ב-100,000 הפניות עקביים עם החוק, ושהממשק לא יציג מצב שאי אפשר להגיע אליו | – |
