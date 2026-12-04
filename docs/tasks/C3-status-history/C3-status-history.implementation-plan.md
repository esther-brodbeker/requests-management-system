# C3 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| שכבה | קובץ | שינוי |
|---|---|---|
| Domain | `Entities/Request.cs` | `TryChangeStatus(newStatus, changedBy, changedAtUtc)` מוסיפה רשומה ל-`StatusHistory` של הפנייה, יחד עם שינוי הסטטוס |
| Application | `Requests/UpdateStatusRequest.cs` | שדה `ChangedBy`: חובה, עד 100 תווים |
| Application | `Requests/StatusHistoryDto.cs` (חדש) | רשומת היסטוריה כפי שה-API מחזיר אותה |
| Application | `Requests/IRequestQueryService.cs` | `GetHistoryAsync(id, cancellationToken)`: מחזיר את הרשימה, או `null` אם הפנייה לא קיימת |
| Infrastructure | `Requests/RequestCommandService.cs` | מעביר את `ChangedBy` ל-`TryChangeStatus`. השמירה נשארת `SaveChanges` אחד |
| Infrastructure | `Requests/RequestQueryService.cs` | מימוש `GetHistoryAsync` |
| Api | `Controllers/RequestsController.cs` | `GET /requests/{id}/history` |
| Api | `Api.http` | `changedBy` בדוגמאות העדכון, ודוגמת היסטוריה |
| Tests | `Domain/RequestTests.cs`, `Requests/UpdateStatusRequestTests.cs` | בדיקות לרשומה החדשה ול-`ChangedBy` |

**ללא חבילות חדשות וללא Migration.** הטבלה והאינדקס `IX_StatusHistory_RequestId_ChangedAt` קיימים מ-A3.

## רישום השינוי ב-Domain
```csharp
public bool TryChangeStatus(RequestStatus newStatus, string changedBy, DateTime changedAtUtc)
{
    if (!RequestStatusTransitions.IsAllowed(Status, newStatus)) return false;

    StatusHistory.Add(new StatusHistory
    {
        PreviousStatus = Status,
        NewStatus = newStatus,
        ChangedAt = changedAtUtc,
        ChangedBy = changedBy
    });

    Status = newStatus;
    UpdatedAt = changedAtUtc;
    return true;
}
```

EF Core מזהה את הרשומה החדשה באוסף, ו-`SaveChanges` כותב את ה-`UPDATE` של הפנייה ואת ה-`INSERT` של הרשומה בטרנזקציה אחת. אם ה-`UPDATE` נכשל בגלל `RowVersion`, כל הטרנזקציה מבוטלת.

## שליפת ההיסטוריה
```csharp
if (!await dbContext.Requests.AnyAsync(r => r.Id == id, cancellationToken)) return null;

return await dbContext.StatusHistory.AsNoTracking()
    .Where(h => h.RequestId == id)
    .OrderBy(h => h.ChangedAt).ThenBy(h => h.Id)
    .Select(StatusHistoryDto.FromEntity)
    .ToListAsync(cancellationToken);
```

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **הרשומה נוצרת בתוך `TryChangeStatus`** | אי אפשר לשנות סטטוס בלי לרשום אותו. C4 ישתמש באותה מתודה ויקבל את הרישום בלי קוד נוסף | יצירת הרשומה בשירות: קל לשכוח אותה בקוד עתידי, למשל ב-Bulk |
| **`SaveChanges` אחד במקום טרנזקציה מפורשת** | EF Core עוטף כל `SaveChanges` בטרנזקציה. העדכון והרשומה נשמרים יחד או לא נשמרים בכלל | `BeginTransaction` מפורש: קוד נוסף בלי תועלת כשיש שמירה אחת |
| **`changedBy` בגוף הבקשה** | אין במערכת הזדהות, והעמודה חובה. הערך גלוי ומתועד כמגבלה | ערך קבוע כמו "system": ההיסטוריה לא הייתה מראה מי שינה. כותרת HTTP: פחות ברורה ללקוח, ולא מתאימה ל-Bulk |
| **404 לפנייה שלא קיימת, רשימה ריקה לפנייה בלי שינויים** | הלקוח יודע להבחין בין "אין פנייה" לבין "אין עדיין שינויים" | רשימה ריקה בשני המקרים: מסתיר מזהה שגוי |
| **ללא Paging בהיסטוריה** | לכל פנייה מספר קטן של שינויים (בנתוני הבדיקה עד 4). השאילתה מסוננת לפנייה אחת, וה-Index מחזיר אותה ממוינת | Paging: מורכבות בממשק בלי צורך. אם פניות יצברו היסטוריה ארוכה, אפשר להוסיף Paging כמו ב-B2 |
| **סדר מהחדש לישן, `Id` כמפתח משני** | השינוי האחרון הוא מה שמחפשים בדרך כלל, ולכן הוא ראשון. האינדקס `IX_StatusHistory_RequestId_ChangedAt` נקרא מהסוף, בלי מיון. `Id` מבטיח סדר קבוע גם לשני שינויים באותו זמן | מהישן לחדש: השינוי האחרון מופיע בסוף הרשימה |
