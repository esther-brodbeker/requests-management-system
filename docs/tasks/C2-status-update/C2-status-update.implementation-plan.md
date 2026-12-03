# C2 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| שכבה | קובץ | תוכן |
|---|---|---|
| Domain | `Entities/Request.cs` | מתודה `TryChangeStatus(newStatus, changedAtUtc)`: בודקת את המעבר לפי C1, ואם הוא מותר מעדכנת את `Status` ואת `UpdatedAt` |
| Application | `Requests/UpdateStatusRequest.cs` (חדש) | גוף הבקשה: `Status` ו-`RowVersion`, עם Validation |
| Application | `Requests/UpdateStatusResult.cs` (חדש) | תוצאת העדכון: `Updated`, `NotFound`, `Conflict` או `InvalidTransition`, עם הנתונים לכל מצב |
| Application | `Requests/IRequestCommandService.cs` (חדש) | `UpdateStatusAsync(id, request, cancellationToken)` |
| Infrastructure | `Requests/RequestCommandService.cs` (חדש) | המימוש מול EF Core |
| Infrastructure | `DependencyInjection.cs` | רישום השירות כ-Scoped |
| Api | `Controllers/RequestsController.cs` | `PATCH /requests/{id}/status`: ממפה את התוצאה לקוד HTTP |
| Api | `Api.http` | דוגמאות לכל המצבים |
| Tests | `Domain/RequestTests.cs`, `Requests/UpdateStatusRequestTests.cs` (חדשים) | בדיקות יחידה |

**ללא חבילות חדשות וללא Migration.** עמודת ה-`RowVersion` והגדרתה כ-Concurrency Token קיימות מ-A3.

## זרימת העדכון (`RequestCommandService`)
```csharp
var request = await dbContext.Requests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
if (request is null) return UpdateStatusResult.NotFound();

// The client's copy is outdated: someone changed the request after the client read it.
var clientRowVersion = UpdateStatusRequest.DecodeRowVersion(input.RowVersion!);
if (clientRowVersion is null || !request.RowVersion.AsSpan().SequenceEqual(clientRowVersion))
    return UpdateStatusResult.Conflict(RequestMappings.Map(request));

if (!request.TryChangeStatus(input.Status!.Value, DateTime.UtcNow))
    return UpdateStatusResult.InvalidTransition(request.Status);

try
{
    // EF Core adds "AND RowVersion = @original" to the UPDATE.
    // If another update won the race, no row matches and EF Core throws.
    await dbContext.SaveChangesAsync(cancellationToken);
}
catch (DbUpdateConcurrencyException)
{
    // Reload the current state for the 409 response (NotFound if the request was deleted meanwhile).
    var current = await dbContext.Requests.AsNoTracking()
        .Where(r => r.Id == id).Select(RequestMappings.ToDto).FirstOrDefaultAsync(cancellationToken);
    return current is null ? UpdateStatusResult.NotFound() : UpdateStatusResult.Conflict(current);
}

return UpdateStatusResult.Updated(RequestMappings.Map(request)); // RowVersion is read back by EF Core after the UPDATE
```

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **`RowVersion` בגוף הבקשה** | אותו ערך Base64 שהלקוח מקבל ב-`RequestDto`. גם ב-Bulk (C4) כל פנייה צריכה `RowVersion` משלה בגוף הבקשה, כך שהחוזה אחיד | כותרת `If-Match` עם ETag: תקנית ב-HTTP, אבל לא מתאימה ל-Bulk ומוסיפה טיפול בכותרות בצד הלקוח |
| **טעינה, בדיקה ושמירה עם Concurrency Token** | מאפשר להבחין בין 404, 409 ו-400 ולהחזיר לכל אחד תשובה ברורה. ההגנה מפני מרוץ נשארת בבסיס הנתונים (`WHERE RowVersion`). ב-C3 רשומת ההיסטוריה תתווסף לאותה שמירה | `ExecuteUpdate` אחד עם `WHERE Id AND RowVersion`: שאילתה אחת, אבל כשלא עודכנה שורה אי אפשר לדעת למה, ואין דרך לבדוק את המעבר לפני העדכון |
| **בדיקת המעבר ב-Domain (`Request.TryChangeStatus`)** | החוק העסקי נשאר ב-Domain ונבדק בבדיקות יחידה. השירות רק טוען ושומר | בדיקה בשירות: לוגיקה עסקית בשכבת התשתית |
| **תוצאה מפורשת (`UpdateStatusResult`) במקום Exceptions** | כל המצבים הם תוצאות צפויות ולא שגיאות. ה-Controller ממפה תוצאה לקוד HTTP במקום אחד, ו-C4 ישתמש באותה תוצאה לכל פנייה | Exceptions שנתפסות ב-Middleware: זרימה עקיפה, ושימוש ב-Exceptions למצבים רגילים |
| **409 לפני 400** | לקוח עם מידע ישן צריך קודם לרענן. אחרת הוא יקבל הודעה על מעבר לא מותר שנובעת מסטטוס שכבר השתנה | בדיקת המעבר קודם: הודעה מטעה במצב הזה |
| **409 מחזיר את הפנייה העדכנית** | הממשק (E4) יכול להציג מיד מה השתנה, בלי בקשה נוספת | 409 בלי תוכן: הלקוח צריך לשלוף שוב |
| **`UpdatedAt` נקבע בשרת ב-UTC** | הלקוח לא יכול לשלוח זמן שגוי, והזמן אחיד בכל המערכת (A3) | זמן מהלקוח: לא אמין |
