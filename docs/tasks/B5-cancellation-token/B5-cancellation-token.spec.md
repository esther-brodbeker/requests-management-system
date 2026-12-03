# B5 – CancellationToken בכל פעולות ה-I/O

**סטטוס:** הושלם
**סעיף במבדק:** §1 | **תלות:** B2 | **מאמץ משוער:** 0.5 שעות

## מטרה
לוודא שכל פעולת I/O במערכת מקבלת CancellationToken ומעבירה אותו הלאה. כשלקוח מבטל בקשה (סוגר את הדף, או ש-`switchMap` ב-Angular מבטל חיפוש קודם), השרת מפסיק את העבודה ולא ממשיך להריץ שאילתות שאיש לא ימתין להן. בנוסף, לאכוף את הכלל בזמן ה-Build, כך שגם קוד עתידי יעמוד בו.

## דרישות מהמבדק
| דרישה | איך היא מתקיימת |
|---|---|
| §1 שימוש ב-CancellationToken בפעולות I/O | כל Action ב-Controller מקבל `CancellationToken`, שמגיע עד כל קריאה ל-EF Core ול-`SqlClient` |
| RULES.md §2: "פעולות I/O תומכות ב-CancellationToken" | הכלל נאכף כשגיאת Build (CA2016) |
| RULES.md §4: עבודה אסינכרונית ללא `.Result` או `.Wait()` | נבדק בקוד: אין שימוש כזה |

## מצב קיים (נבדק בקוד)
| מקום | פעולת I/O | מקבלת Token |
|---|---|---|
| `RequestsController.GetRequests` | `GetRequestsAsync` | ✅ |
| `RequestsController.GetSummary` | `GetSummaryAsync` | ✅ |
| `RequestQueryService.GetRequestsAsync` | `CountAsync`, `ToListAsync` | ✅ |
| `RequestQueryService.GetSummaryAsync` | שתי קריאות `ToDictionaryAsync` | ✅ |
| `DatabaseSeeder.SeedAsync` | `MigrateAsync`, `AnyAsync`, `OpenAsync`, `BeginTransactionAsync`, `WriteToServerAsync`, `CommitAsync` | ✅ |
| `Program.cs` (`--seed`) | `SeedAsync`, עם Token שמבוטל ב-Ctrl+C | ✅ |

## התנהגות
- כשהלקוח מתנתק, ASP.NET Core מבטל את ה-Token של הבקשה (`HttpContext.RequestAborted`). EF Core מבטל את השאילתה שרצה, ושאילתות שטרם החלו אינן נשלחות.
- בקשה שבוטלה אינה נרשמת בלוג כשגיאה, כי אין לקוח שיקבל תשובה.
- קוד חדש שקורא למתודה אסינכרונית שיש לה גרסה עם `CancellationToken`, בלי להעביר אותו, נכשל ב-Build.

## לא נכלל
- טיפול גלובלי בשגיאות (D1).
- ביטול בקשות קודמות בצד ה-Client עם `switchMap` (E3).
- Endpoints חדשים (C2 ואילך): יקבלו Token לפי אותו כלל, והאכיפה ב-Build תבדוק אותם.

## קריטריוני קבלה
- כל פעולות ה-I/O מקבלות Token (טבלת המצב הקיים).
- CA2016 מוגדר כשגיאה, ו-`dotnet build` עובר בלי אזהרות.
- ביטול בקשה באמצע עוצר את השאילתות שנותרו, בלי שגיאה בלוג.
- `dotnet test` עובר.
