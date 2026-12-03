# D3 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| שכבה | קובץ | שינוי |
|---|---|---|
| Infrastructure | `Requests/RequestSummaryCache.cs` (חדש) | המפתח, ה-Expiration וה-Invalidation של הסיכום, במקום אחד |
| Infrastructure | `Requests/RequestQueryService.cs` | `GetSummaryAsync` קורא דרך ה-Cache. השאילתות עצמן לא משתנות |
| Infrastructure | `Requests/RequestCommandService.cs` | Invalidation אחרי שמירה שהצליחה, בעדכון בודד וב-Bulk |
| Infrastructure | `DependencyInjection.cs` | `AddMemoryCache` ורישום `RequestSummaryCache` כ-Singleton |
| Tests | `Requests/RequestSummaryCacheTests.cs` (חדש) | בדיקות למנגנון ה-Cache |

**ללא חבילות חדשות.** `IMemoryCache` (`Microsoft.Extensions.Caching.Memory`) הוא חלק מ-ASP.NET Core, ו-EF Core כבר תלוי בו.

## המחלקה `RequestSummaryCache`
```csharp
// Caches the request summary in the server's memory. Singleton: one cache for all requests.
public sealed class RequestSummaryCache(IMemoryCache cache)
{
    public static readonly TimeSpan Expiration = TimeSpan.FromSeconds(60);
    private const string Key = "requests:summary";

    // Cancelled by Invalidate. Every cached summary depends on the current source.
    private CancellationTokenSource invalidation = new();

    public async Task<RequestSummaryDto> GetOrLoadAsync(
        Func<CancellationToken, Task<RequestSummaryDto>> load, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(Key, out RequestSummaryDto? cached))
        {
            return cached!;
        }

        // Taken before loading: if a status update is saved while the summary is loading,
        // the token is already cancelled, and the result is not stored.
        var changeToken = new CancellationChangeToken(Volatile.Read(ref invalidation).Token);

        var summary = await load(cancellationToken);
        cache.Set(Key, summary, new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(Expiration)
            .AddExpirationToken(changeToken));

        return summary;
    }

    // Called after status changes are saved. Removes the cached summary and marks any summary
    // that is loading right now as outdated.
    public void Invalidate() =>
        Interlocked.Exchange(ref invalidation, new CancellationTokenSource()).Cancel();
}
```

## איך זה עובד
1. **קריאה:** אם הסיכום ב-Cache, הוא מוחזר מיד. אחרת הוא מחושב בשאילתות של B4 ונשמר עם Expiration של 60 שניות.
2. **Invalidation:** אחרי `SaveChangesAsync` שהצליח, השירות קורא ל-`Invalidate`. ה-Token שהערך השמור תלוי בו מבוטל, וה-Cache מסיר את הערך.
3. **עדכון בזמן חישוב:** בקשה A מתחילה לחשב את הסיכום. בזמן הזה בקשה B שומרת עדכון ומבטלת את ה-Token. A מסיימת עם תוצאה שאולי לא כוללת את העדכון של B. A מנסה לשמור אותה עם Token שכבר בוטל, ולכן `IMemoryCache` לא שומר אותה. הבקשה הבאה מחשבת מחדש. בלי המנגנון הזה, התוצאה המיושנת הייתה נשארת ב-Cache עד ה-Expiration.
4. **Bulk:** `Invalidate` נקרא פעם אחת, רק אם לפחות פנייה אחת עודכנה.
5. **ביטול בקשה או שגיאה בחישוב:** החריגה עוברת הלאה, ושום דבר לא נשמר ב-Cache.

## Lifetimes
| רכיב | Lifetime | למה |
|---|---|---|
| `IMemoryCache` | Singleton | ה-Cache משותף לכל הבקשות |
| `RequestSummaryCache` | Singleton | מחזיק את ה-Token של ה-Invalidation, שחייב להיות אחד לכל השרת |
| `RequestQueryService`, `RequestCommandService` | Scoped (ללא שינוי) | שירות Scoped יכול להשתמש ב-Singleton |

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **`IMemoryCache` מקומי** | מובנה, בלי תשתית ובלי חבילות. מתאים למופע שרת אחד | Redis או `HybridCache`: נדרשים רק כשיש כמה מופעים (ראו האפיון) |
| **מחלקה אחת לסיכום** (`RequestSummaryCache`) | המפתח, ה-Expiration וה-Invalidation במקום אחד. שני השירותים לא מכירים את פרטי ה-Cache | שימוש ישיר ב-`IMemoryCache` בשני השירותים: המפתח והמדיניות משוכפלים |
| **Invalidation מפורש אחרי שמירה** | הסיכום נכון מיד אחרי עדכון | Expiration קצר בלבד: נתון מיושן עד שהזמן עובר |
| **Token שנלקח לפני החישוב** | מונע שמירה של תוצאה שחושבה בזמן עדכון | `Remove` בלבד: תוצאה מיושנת שנשמרה אחרי ה-`Remove` נשארת עד ה-Expiration |
| **Absolute Expiration ולא Sliding** | הערך מתחדש לפחות פעם בדקה גם כשהוא נקרא כל הזמן | Sliding: ערך שנקרא כל הזמן לא פג לעולם, ושינויים שלא עברו דרך ה-API לא מופיעים |
| **בלי נעילה בחישוב** | כמה בקשות שמגיעות יחד כשה-Cache ריק עשויות לחשב במקביל. כל חישוב הוא שתי שאילתות קצרות, וזה קורה רק פעם בדקה או אחרי עדכון | נעילה (`SemaphoreSlim`) או `HybridCache`: קוד או חבילה נוספים לחיסכון קטן |
