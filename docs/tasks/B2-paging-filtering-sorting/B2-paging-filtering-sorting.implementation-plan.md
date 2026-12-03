# B2 – תוכנית מימוש

**סטטוס:** הושלם

## זרימת בקשה
```
GET /requests?status=InProgress&sortBy=Priority&page=2
  → RequestsController          (Api: מקבל ומחזיר, ללא לוגיקה)
  → IRequestQueryService        (Application: ממשק)
  → RequestQueryService         (Infrastructure: בונה IQueryable)
  → SQL Server                  (WHERE + ORDER BY + OFFSET/FETCH)
```

## קבצים
| קובץ | תוכן |
|---|---|
| `src/Application/Requests/IRequestQueryService.cs` | ממשק: `GetRequestsAsync(parameters, cancellationToken)` |
| `src/Infrastructure/Requests/RequestQueryService.cs` | מימוש: סינון, מיון, דפדוף ו-Projection ל-DTO |
| `src/Infrastructure/DependencyInjection.cs` | רישום השירות כ-Scoped |
| `src/Api/Controllers/RequestsController.cs` | `GET /requests` |
| `src/Api/Api.http` | דוגמאות בקשה לבדיקה ידנית, במקום דוגמת התבנית |

**ללא חבילות חדשות.**

## בניית השאילתה
1. `AsNoTracking()`: קריאה בלבד, בלי מעקב שינויים.
2. סינון: כל מסנן שקיים מוסיף `Where`.
3. ספירה: `CountAsync` על השאילתה המסוננת.
4. מיון: השדה והכיוון שנבחרו, ואחריהם `Id` באותו כיוון.
5. דפדוף: `Skip((page - 1) * pageSize).Take(pageSize)`.
6. Projection: `Select(RequestMappings.ToDto)`. נשלפות רק עמודות ה-DTO.
7. `ToListAsync(cancellationToken)`: רק בשלב הזה השאילתה רצה ונטענת לזיכרון.

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **שירות שאילתות ב-Infrastructure שמממש ממשק מ-Application** | ה-Controller תלוי בממשק בלבד. השירות עובד ישירות מול `AppDbContext` | Repository גנרי ועליו Service: שכבה נוספת שלא מוסיפה ערך מעל EF Core (Over-Engineering) |
| **Offset Pagination** (`OFFSET/FETCH`) | פשוט, מאפשר קפיצה לכל עמוד ומספר עמודים כולל, כנדרש בממשק עם דפדוף | Keyset (Cursor) Pagination: מהיר יותר בעמודים עמוקים, אך אינו מאפשר ניווט לעמוד מסוים ומספר עמודים כולל, ומסבך מיון דינמי לפי שלושה שדות. עלות העמוד העמוק נמדדת (בדיקה 16) |
| **`Id` כמיון משני** | בלעדיו, פניות עם אותה עדיפות או אותה כותרת עלולות להופיע בשני דפים או לא להופיע כלל | – |
| **שתי שאילתות: ספירה ודף** | הלקוח צריך את מספר העמודים. שאילתת הספירה משתמשת באותו `WHERE` ובאותם אינדקסים | `COUNT(*) OVER()` בשאילתה אחת: מוסיף את הספירה לכל שורה ואינו נתמך ישירות ב-LINQ |
| **התאמה מדויקת ל-OrganizationName ו-AssignedTo** | מאפשרת חיפוש ישיר באינדקס (`IX_Requests_OrganizationName`, `IX_Requests_AssignedTo_Status`). חיפוש חלקי נעשה ב-B3 | `Contains` כבר כאן: מונע שימוש באינדקס ומכפיל את תפקיד החיפוש |
| **נרמול תאריכים ל-UTC** | תאריך עם `Z` מגיע מה-Model Binding בשעון מקומי, ותאריך בלי אזור זמן מגיע כ-Unspecified. שניהם מומרים ל-UTC, כמו הנתונים בבסיס הנתונים | – |
| **דף מעבר לסוף מחזיר 200 עם רשימה ריקה** | זו תשובה תקינה לבקשה תקינה. `totalCount` ו-`totalPages` מאפשרים ללקוח לחזור לעמוד קיים | 404: מתאים למשאב שאינו קיים, ולא לדף ריק |

## אינדקסים שתומכים בשאילתות
| תרחיש | אינדקס |
|---|---|
| סינון לפי Status ומיון לפי CreatedAt | `IX_Requests_Status_CreatedAt` |
| סינון לפי AssignedTo (ו-Status) | `IX_Requests_AssignedTo_Status` |
| סינון לפי OrganizationName | `IX_Requests_OrganizationName` |
| טווח תאריכים ומיון לפי CreatedAt | `IX_Requests_CreatedAt` |

מיון לפי Priority או Title ממיין רק את התוצאות המסוננות. ההשפעה על הביצועים תימדד ב-F3.
