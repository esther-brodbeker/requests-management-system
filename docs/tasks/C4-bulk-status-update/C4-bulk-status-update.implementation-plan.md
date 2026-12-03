# C4 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| שכבה | קובץ | שינוי |
|---|---|---|
| Application | `Requests/BulkUpdateStatusRequest.cs` (חדש) | גוף הבקשה עם Validation: `Status`, `ChangedBy`, `Items` (1–100, ללא כפילויות) |
| Application | `Requests/BulkUpdateStatusResponse.cs` (חדש) | `Succeeded`, `Failed` ו-`Results`: תוצאה לכל פנייה |
| Application | `Requests/UpdateStatusResult.cs` | ללא שינוי. כל שורה בתשובה בנויה מאותה תוצאה של C2, יחד עם המזהה |
| Application | `Requests/IRequestCommandService.cs` | `BulkUpdateStatusAsync(input, cancellationToken)` |
| Infrastructure | `Requests/RequestCommandService.cs` | המימוש. הבדיקה של כל פנייה עוברת לפונקציה משותפת לעדכון הבודד ול-Bulk |
| Api | `Controllers/RequestsController.cs` | `POST /requests/bulk-status` |
| Api | `Api.http` | דוגמה |
| Tests | `Requests/BulkUpdateStatusRequestTests.cs` (חדש) | בדיקות Validation |

**ללא חבילות חדשות וללא Migration.**

## זרימת העדכון
1. **טעינה בשאילתה אחת:** `WHERE Id IN (...)` לכל המזהים בבקשה. לא שאילתה לכל פנייה.
2. **בדיקה לכל פנייה:** אותה פונקציה של C2. לא נמצאה, Conflict לפי `rowVersion`, מעבר לא מותר, או `TryChangeStatus` שמשנה את הפנייה ומוסיף רשומת היסטוריה (C3).
3. **שמירה:** `SaveChanges` אחד לכל הפניות שהשתנו. ב-SQL Server זו טרנזקציה אחת עם Batch של פקודות, ולכן מהירה.
4. **Conflict בזמן השמירה:** אם משתמש אחר עדכן פניות בין הטעינה לשמירה, EF Core זורק `DbUpdateConcurrencyException` והטרנזקציה כולה מבוטלת. SQL Server עוצר את ה-Batch בפנייה הראשונה שנכשלה, ולכן EF Core מדווח רק עליה. שאילתה אחת קוראת את ה-`RowVersion` הנוכחי של כל הפניות שעדיין ממתינות לשמירה, וכל פנייה שהשתנתה מאז שנטענה מוצאת מהשמירה באותו סיבוב, יחד עם רשומת ההיסטוריה שלה. השאר נשמרות שוב. הלולאה מסתיימת כי בכל סיבוב יוצאת לפחות פנייה אחת, ובדרך כלל מספיקה שמירה חוזרת אחת.
5. **תשובה:** תוצאה לכל פנייה, בסדר שבו נשלחה. לפניות שנכשלו ב-Conflict בזמן השמירה נטען המצב העדכני בשאילתה אחת.

```csharp
while (changed.Count > 0)
{
    try
    {
        await dbContext.SaveChangesAsync(cancellationToken);
        break;
    }
    catch (DbUpdateConcurrencyException exception)
    {
        // The whole transaction was rolled back. Find every request that changed since it was loaded
        // (one query), drop them with their history records, and save the rest again.
        var outdated = /* changed requests whose current RowVersion in the database differs from the loaded one */;
        foreach (var request in outdated)
        {
            lostRace.Add(request.Id);
            changed.Remove(request);
            Detach(request);
        }
    }
}
```

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **סטטוס יעד אחד לכל הבקשה** | מתאים לשימוש בממשק: בוחרים פניות ובוחרים סטטוס. חוזה פשוט יותר | סטטוס נפרד לכל פנייה: גמישות שאינה נדרשת במבדק |
| **`200` עם תוצאה לכל פנייה** | הבקשה עצמה טופלה. ההצלחה או הכישלון של כל פנייה מופיעים בתוצאה שלה, יחד עם `succeeded` ו-`failed` | `207 Multi-Status`: קוד של WebDAV, פחות מוכר ללקוחות. `409` כשחלק נכשל: מטעה, כי חלק מהפניות עודכנו |
| **`400` לכל הבקשה כשהקלט עצמו לא תקין** | יותר מ-100 פניות, מזהה כפול או `rowVersion` לא תקין הם שגיאה של הלקוח בבניית הבקשה, ולא מצב של פנייה מסוימת | תוצאת שגיאה לכל פנייה: מסתיר שגיאה בקוד הלקוח |
| **שמירה אחת, ושמירה חוזרת רק כשיש Conflict** | במקרה הרגיל (אין מרוץ) כל הפניות נשמרות ב-Batch אחד. ה-Conflict כבר נבדק לפני השמירה, ולכן שמירה חוזרת נדירה. כשהיא נדרשת, כל הפניות שהשתנו מוצאות בסיבוב אחד, ולא אחת בכל פעם: בבדיקה של 5 בקשות מקבילות נדרשו 4 שמירות שנכשלו בסך הכול, אחת לכל בקשה שהפסידה | `SaveChanges` נפרד לכל פנייה: פשוט יותר, אבל 100 טרנזקציות וקריאות לבסיס הנתונים בכל בקשה. All-or-Nothing: נדחה בהחלטה 2 |
| **בדיקה משותפת לעדכון בודד ול-Bulk** | אותם כללים ואותו סדר בדיקות בשני המקומות, בלי שכפול | קוד נפרד ל-Bulk: סיכון שהכללים יתפצלו |
| **מזהה כפול נדחה** | אותה פנייה פעמיים באותה בקשה היא טעות של הלקוח, והעדכון השני תמיד היה נכשל ב-Conflict | עדכון הראשון והתעלמות מהשני: התנהגות לא צפויה |
