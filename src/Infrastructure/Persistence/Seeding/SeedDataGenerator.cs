using Domain.Entities;
using Domain.Enums;

namespace Infrastructure.Persistence.Seeding;

public sealed record SeedData(IReadOnlyList<Request> Requests, IReadOnlyList<StatusHistory> History);

// Builds the seed data in memory, without touching the database.
// A fixed random seed and a fixed base date make every run produce exactly the same data.
public static class SeedDataGenerator
{
    public static readonly DateTime BaseDateUtc = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    private const int RandomSeed = 42;
    private const long MinAgeSeconds = 24 * 60 * 60;          // 1 day
    private const long MaxAgeSeconds = 730L * 24 * 60 * 60;   // 2 years
    private const int CompletedViaWaitingPercent = 30;

    // Weights are percentages and must sum to 100.
    private static readonly (RequestStatus Value, int Weight)[] StatusWeights =
    [
        (RequestStatus.New, 15),
        (RequestStatus.InProgress, 25),
        (RequestStatus.Waiting, 15),
        (RequestStatus.Completed, 45)
    ];

    private static readonly (RequestPriority Value, int Weight)[] PriorityWeights =
    [
        (RequestPriority.Low, 30),
        (RequestPriority.Medium, 50),
        (RequestPriority.High, 20)
    ];

    private static readonly string[] TitleActions =
    [
        "בקשה לעדכון", "בירור בנושא", "תקלה בנושא", "שאלה לגבי",
        "בקשה לאישור", "הגשת מסמכים בנושא", "בקשה לבדיקת", "תלונה בנושא"
    ];

    private static readonly string[] TitleTopics =
    [
        "פרטי הארגון", "הרשאות גישה", "חשבונית", "דוח חודשי", "תשלום",
        "הסכם התקשרות", "רישום עובדים", "אישור העסקה", "הדרכת משתמשים",
        "חיבור למערכת", "החזר כספי", "שינוי כתובת", "אנשי קשר", "היקף משרה"
    ];

    private static readonly string[] OrganizationPrefixes =
    [
        "אור", "גל", "שחר", "הדר", "נתיב", "אופק", "רימון", "ארז", "תמר", "יהלום",
        "פסגה", "מעיין", "גפן", "אלון", "כרמל", "נחל", "שקד", "זית", "ברק", "דקל"
    ];

    private static readonly string[] OrganizationSuffixes =
    [
        "מערכות", "שירותים", "תעשיות", "לוגיסטיקה", "הנדסה", "ייעוץ", "טכנולוגיות",
        "סחר", "בנייה", "מזון", "תקשורת", "השקעות", "אנרגיה", "תוכנה", "ניהול",
        "שיווק", "חינוך", "תחבורה", "ביטוח", "נכסים", "פיננסים", "מחשוב", "אבטחה",
        "הפקות", "קמעונאות"
    ];

    private static readonly string[] Handlers =
    [
        "דוד כהן", "משה לוי", "יעקב מזרחי", "אברהם פרץ", "יצחק ביטון",
        "שמואל דהן", "אהרן אברהם", "חיים פרידמן", "יוסף שפירא", "מרדכי אזולאי",
        "רחל כהן", "לאה לוי", "שרה גולדברג", "רבקה פרידמן", "מרים שטרן",
        "אסתר וייס", "חנה רוזנברג", "דבורה כץ", "יהודית ברגר", "נחמה קליין",
        "בנימין הלוי", "אליהו עמר", "נתן אדלר", "ישראל גרין", "שלמה רוזן"
    ];

    public static SeedData Generate(int requestCount)
    {
        var random = new Random(RandomSeed);
        var organizations = BuildOrganizations();

        var requests = new List<Request>(requestCount);
        var history = new List<StatusHistory>(requestCount * 2);
        long historyId = 0;

        for (var id = 1; id <= requestCount; id++)
        {
            var status = Pick(random, StatusWeights);
            var priority = Pick(random, PriorityWeights);
            var createdAt = BaseDateUtc.AddSeconds(-random.NextInt64(MinAgeSeconds, MaxAgeSeconds));

            // Half of the New requests are not assigned yet. Every other request has a handler.
            var assignedTo = status == RequestStatus.New && random.Next(2) == 0
                ? null
                : Handlers[random.Next(Handlers.Length)];

            var title = $"{TitleActions[random.Next(TitleActions.Length)]} {TitleTopics[random.Next(TitleTopics.Length)]}";
            var organization = organizations[random.Next(organizations.Count)];

            var path = BuildStatusPath(status, random);
            var changeTimes = BuildChangeTimes(createdAt, path.Count - 1, random);

            for (var step = 1; step < path.Count; step++)
            {
                history.Add(new StatusHistory
                {
                    Id = ++historyId,
                    RequestId = id,
                    PreviousStatus = path[step - 1],
                    NewStatus = path[step],
                    ChangedAt = changeTimes[step - 1],
                    ChangedBy = assignedTo ?? "system"
                });
            }

            requests.Add(new Request
            {
                Id = id,
                Title = title,
                OrganizationName = organization,
                Status = status,
                Priority = priority,
                AssignedTo = assignedTo,
                CreatedAt = createdAt,
                UpdatedAt = changeTimes.Count > 0 ? changeTimes[^1] : createdAt
            });
        }

        return new SeedData(requests, history);
    }

    private static List<string> BuildOrganizations()
    {
        var organizations = new List<string>(OrganizationPrefixes.Length * OrganizationSuffixes.Length);
        foreach (var prefix in OrganizationPrefixes)
        {
            foreach (var suffix in OrganizationSuffixes)
            {
                organizations.Add($"{prefix} {suffix}");
            }
        }

        return organizations;
    }

    // The natural flow of a request: New -> InProgress -> (Waiting -> InProgress) -> Completed.
    // Every step is an allowed transition (RequestStatusTransitions); a unit test checks it.
    private static List<RequestStatus> BuildStatusPath(RequestStatus finalStatus, Random random)
    {
        var path = new List<RequestStatus> { RequestStatus.New };
        if (finalStatus == RequestStatus.New)
        {
            return path;
        }

        path.Add(RequestStatus.InProgress);

        if (finalStatus == RequestStatus.Waiting)
        {
            path.Add(RequestStatus.Waiting);
        }
        else if (finalStatus == RequestStatus.Completed)
        {
            if (random.Next(100) < CompletedViaWaitingPercent)
            {
                path.Add(RequestStatus.Waiting);
                path.Add(RequestStatus.InProgress);
            }

            path.Add(RequestStatus.Completed);
        }

        return path;
    }

    // Change times fall between CreatedAt and the base date, in ascending order.
    private static List<DateTime> BuildChangeTimes(DateTime createdAt, int count, Random random)
    {
        var spanSeconds = (long)(BaseDateUtc - createdAt).TotalSeconds;
        var offsets = new List<long>(count);
        for (var i = 0; i < count; i++)
        {
            offsets.Add(random.NextInt64(1, spanSeconds + 1));
        }

        offsets.Sort();
        return offsets.Select(offset => createdAt.AddSeconds(offset)).ToList();
    }

    private static T Pick<T>(Random random, (T Value, int Weight)[] options)
    {
        var roll = random.Next(100);
        foreach (var (value, weight) in options)
        {
            if (roll < weight)
            {
                return value;
            }

            roll -= weight;
        }

        return options[^1].Value;
    }
}
