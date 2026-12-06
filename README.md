# מערכת ניהול פניות

מערכת לניהול פניות המתקבלות מארגונים ומעסיקים. המשתמשים מאתרים פניות, מסננים, ממיינים ומדפדפים, מעדכנים סטטוס (גם לכמה פניות יחד), צופים בהיסטוריית השינויים של כל פנייה ובנתונים מסכמים. המערכת מיועדת לעבודה של כמה משתמשים במקביל, מעל 100,000 פניות.

- **Backend:** ASP.NET Core Web API ב-.NET 10, עם Entity Framework Core ו-SQL Server.
- **Frontend:** Angular 22.
- כל הסינון, המיון, הדפדוף והחיפוש נעשים בבסיס הנתונים, ולשרת חוזר רק הדף המבוקש.

**מה לקרוא ובאיזה סדר:**
1. [הרצה מאפס](#הרצה-מאפס) והרצת הבדיקות, כדי לראות את המערכת עובדת.
2. [החלטות טכנולוגיות](#החלטות-טכנולוגיות) ו[מגבלה ידועה ושיפור אפשרי](#מגבלה-ידועה-ושיפור-אפשרי).
3. הפרקים לפי נושא: שליפת נתונים, אינדקסים, Concurrency, Bulk ו-Cache.
4. [docs/tasks/](docs/tasks/) הוא תיעוד לפי משימה (אפיון, תוכנית מימוש ותוצאות בדיקה). אין חובה לקרוא אותו, והוא משמש לעיון בלבד.

## דרישות מוקדמות
| רכיב | גרסה | הערה |
|---|---|---|
| .NET SDK | 10.0 | נבדק עם 10.0.401 |
| SQL Server LocalDB | 2019 ומעלה | מגיע עם Visual Studio, או בהתקנה של SQL Server Express. אפשר גם SQL Server אחר, ראו [בסיס נתונים אחר](#בסיס-נתונים-אחר) |
| Node.js | ‎22.22.3 ומעלה, ‎24.15 ומעלה, או 26 ומעלה | הגרסאות ש-Angular 22 תומך בהן. נבדק עם 26.14 |

בדיקה מהירה שהכלים מותקנים:
```powershell
dotnet --version
sqllocaldb info
node --version
```

## הרצה מאפס
כל הפקודות מורצות מתיקיית השורש של המאגר.

### 1. הכנת בסיס הנתונים
```powershell
dotnet run --project src/Api -- --seed
```
- יוצר את בסיס הנתונים `RequestsManagement` ב-LocalDB, מריץ את ה-Migrations ומוסיף 100,000 פניות עם היסטוריית סטטוסים. לוקח כמה שניות.
- **הצלחה:** בסוף מופיעה בלוג השורה `Seeding completed`, והתוכנית מסתיימת בלי להפעיל שרת.
- הנתונים נוצרים מאותו Seed קבוע, ולכן זהים בכל הרצה. הרצה חוזרת לא מוסיפה נתונים: מופיעה ההודעה `Seeding skipped: the Requests table already contains data`.

### 2. הפעלת ה-API
```powershell
dotnet run --project src/Api --launch-profile http
```
- **הצלחה:** בלוג מופיע `Now listening on: http://localhost:5026`.
- בדיקה בדפדפן: [http://localhost:5026/requests?pageSize=1](http://localhost:5026/requests?pageSize=1) מחזיר JSON עם `totalCount: 100000`.
- ה-API נשאר פועל. את שאר הפקודות מריצים בחלון נוסף.

### 3. הפעלת ה-Angular
```powershell
cd client
npm ci
npm start
```
- `npm ci` מתקין בדיוק את הגרסאות שב-`package-lock.json`. נדרש רק בפעם הראשונה.
- **הצלחה:** בלוג מופיע `Local: http://localhost:4200/`. פותחים את [http://localhost:4200](http://localhost:4200) ורואים את הסיכום ואת רשימת הפניות.
- אם PowerShell חוסם את `npm` בגלל מדיניות הרצת סקריפטים, מריצים `npm.cmd` במקום `npm` (למשל `npm.cmd ci`).

### בסיס נתונים אחר
מחרוזת החיבור מוגדרת ב-[appsettings.Development.json](src/Api/appsettings.Development.json) ומצביעה ל-LocalDB עם Windows Authentication, בלי סיסמה. כדי להשתמש ב-SQL Server אחר, מגדירים משתנה סביבה באותו חלון לפני שלבים 1 ו-2. כך לא משנים קבצים בפרויקט, ואין מחרוזת חיבור אמיתית במאגר:
```powershell
$env:ConnectionStrings__DefaultConnection = "Server=<server>;Database=RequestsManagement;Trusted_Connection=True;TrustServerCertificate=True"
```

**ב-Mac או Linux (או בלי LocalDB):** אפשר להרים SQL Server בקונטיינר Docker, ולהגדיר מחרוזת חיבור עם משתמש וסיסמה. הסיסמה היא לבחירתכם (נדרשת סיסמה חזקה), ואינה נשמרת במאגר:
```powershell
docker run -e ACCEPT_EULA=Y -e "MSSQL_SA_PASSWORD=<סיסמה>" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
$env:ConnectionStrings__DefaultConnection = "Server=localhost,1433;Database=RequestsManagement;User Id=sa;Password=<סיסמה>;TrustServerCertificate=True"
$env:REQUESTS_TEST_CONNECTION = "Server=localhost,1433;Database=RequestsManagement_Tests;User Id=sa;Password=<סיסמה>;TrustServerCertificate=True"
```
אחרי זה ממשיכים בשלבים 1 ו-2, ו-`dotnet test` רץ מול אותו שרת. ב-Linux ובמק מחליפים את `$env:NAME = "..."` ב-`export NAME="..."`.

### איפוס ויצירה מחדש של הנתונים
כדי למחוק את בסיס הנתונים וליצור אותו מחדש עם אותם 100,000 פניות (באותו חלון שבו הוגדר משתנה הסביבה, אם הגדרתם):
```powershell
dotnet tool restore
dotnet ef database drop --project src/Api --force
dotnet run --project src/Api -- --seed
```
`dotnet tool restore` מתקין את `dotnet-ef` בגרסה שב-[dotnet-tools.json](dotnet-tools.json), ונדרש רק בפעם הראשונה.

## הרצת הבדיקות
**Backend** (בדיקות יחידה ובדיקות Integration):
```powershell
dotnet test
```
- בדיקות ה-Integration מריצות את ה-API כולו מול SQL Server אמיתי, בבסיס נתונים נפרד בשם `RequestsManagement_Tests`. הוא נוצר מה-Migrations בתחילת הריצה ונמחק בסופה, כך שנתוני הפיתוח לא משתנים.
- כדי להריץ אותן מול SQL Server אחר, מגדירים את משתנה הסביבה `REQUESTS_TEST_CONNECTION`.
- הרצת בדיקות היחידה בלבד, בלי בסיס נתונים: `dotnet test --filter "Category!=Integration"`.

**Frontend:**
```powershell
cd client
npm test -- --watch=false
```

## טכנולוגיות וגרסאות
| תחום | טכנולוגיה | גרסה |
|---|---|---|
| Backend | .NET, ASP.NET Core Web API | 10.0 |
| גישה לנתונים | Entity Framework Core (SqlServer) | 10.0.15 |
| כלי Migrations | dotnet-ef (כלי מקומי ב-[dotnet-tools.json](dotnet-tools.json)) | 10.0.15 |
| תיעוד API | Microsoft.AspNetCore.OpenApi | 10.0.12 |
| בסיס נתונים | SQL Server LocalDB | נבדק עם SQL Server 2025 Express LocalDB |
| Frontend | Angular | 22.3 |
| | RxJS | 7.8 |
| | TypeScript | 6.0 |
| בדיקות Backend | xUnit | 2.9.3 |
| | Microsoft.AspNetCore.Mvc.Testing | 10.0.12 |
| בדיקות Frontend | Vitest | 5.0 |

לא נוסף שום Framework מעבר לאלה: אין MediatR, AutoMapper או ספריית Validation חיצונית.

## מבנה הפתרון
```
RequestsManagement.sln
├── src/
│   ├── Domain/           ישויות, Enums וכללי מעברי הסטטוס. ללא תלויות
│   ├── Application/      חוזי השירותים, DTOs, פרמטרי שליפה, Validation ו-Mapping
│   ├── Infrastructure/   EF Core: DbContext, Migrations, Seeding, מימוש השליפות והעדכונים, Cache
│   └── Api/              Controller, טיפול בשגיאות, Logging ו-Program.cs
├── tests/
│   └── Api.Tests/        בדיקות יחידה, ו-Integration מול SQL Server (Integration/)
├── client/               Angular
└── docs/                 תכנון, החלטות ותיעוד
```

**השכבות:** כל שכבה תלויה רק בשכבות שמתחתיה: `Api → Infrastructure → Application → Domain`. ה-Controller דק ומעביר את העבודה לשירותים (`IRequestQueryService` לשליפה, `IRequestCommandService` לעדכון), שמחזירים DTOs בלבד ולא Entities.

**Angular** (`client/src/app/requests/`):
| קובץ או תיקייה | אחריות |
|---|---|
| `requests-api.service.ts` | כל הקריאות ל-API |
| `request-list/` | המסך הראשי: סינון, חיפוש, מיון, דפדוף ועדכון סטטוס |
| `request-summary/` | הנתונים המסכמים |
| `status-history/` | היסטוריית השינויים של פנייה |
| `status-editor/` | בחירת סטטוס חדש בשורה |
| `name-picker/` | שדה עם הצעות לשמות ארגונים ומטפלים |
| `http-errors.ts` | תרגום שגיאות השרת להודעות למשתמש |

## ה-API
| פעולה | תיאור |
|---|---|
| `GET /requests` | רשימה עם דפדוף, סינון, חיפוש ומיון |
| `GET /requests/summary` | ספירה לפי סטטוס ולפי עדיפות |
| `GET /requests/organizations` | שמות הארגונים, להצעות בסינון |
| `GET /requests/assignees` | שמות המטפלים, להצעות בסינון |
| `GET /requests/{id}/history` | היסטוריית הסטטוסים של פנייה |
| `PATCH /requests/{id}/status` | עדכון סטטוס עם בקרת Concurrency |
| `POST /requests/bulk-status` | עדכון סטטוס של עד 100 פניות |

- בסביבת Development, תיאור ה-OpenAPI זמין ב-[http://localhost:5026/openapi/v1.json](http://localhost:5026/openapi/v1.json).
- הקובץ [src/Api/Api.http](src/Api/Api.http) מכיל קריאות לדוגמה שאפשר להריץ מ-Visual Studio או מ-VS Code.

## שליפת נתונים בלי טעינה לזיכרון
כל הסינון, החיפוש, המיון והדפדוף נעשים ב-SQL Server. לשרת ה-API חוזר רק הדף המבוקש, ולדפדפן רק אותו.

- **השאילתה נבנית כ-`IQueryable`:** כל מסנן מוסיף תנאי `WHERE`, והמיון והדפדוף מתורגמים ל-`ORDER BY` ו-`OFFSET ... FETCH`. שום חלק לא מבוצע בזיכרון ([RequestQueryService.cs](src/Infrastructure/Requests/RequestQueryService.cs)).
- **הספירה הכוללת** נעשית ב-`COUNT` בבסיס הנתונים, בשאילתה נפרדת עם אותם מסננים.
- **הדף נטען בשני שלבים, בשאילתה אחת:** תת-שאילתה ממיינת רק את המזהים ובוחרת את מזהי הדף, ורק השורות האלה נטענות. מיון של שורות מלאות בדף עמוק דרש כ-80MB זיכרון ב-SQL Server, ועכשיו העמוד האחרון מתוך 5,000 דורש כ-1MB.
- **רק השדות הנדרשים:** השאילתה ממירה ישירות ל-DTO (`Select`), בלי `Include` ובלי מעקב שינויים (`AsNoTracking`).
- **גודל הדף מוגבל:** ברירת המחדל היא 20, והמקסימום 100. ערך גדול יותר מחזיר `400`.
- **הסיכום** מחושב ב-`GROUP BY`, ולזיכרון נטענות רק 7 שורות ספירה (4 סטטוסים, 3 עדיפויות).
- **רשימות השמות** להצעות בסינון נשלפות ב-`DISTINCT` על האינדקס: 500 ארגונים ו-25 מטפלים, ולא 100,000 שורות.
- **ההיסטוריה** נשלפת לפנייה אחת בלבד, ורק כשהמשתמש פותח אותה.

החלטות 4, 5 ו-6 ב-[decisions.md](docs/decisions.md). בדיקות: [RequestQueryTests.cs](tests/Api.Tests/Integration/RequestQueryTests.cs).

## בסיס הנתונים והאינדקסים
**SQL Server**, כי המודל יחסי (פניות והיסטוריית שינויים), `rowversion` מובנה מספק בקרת Concurrency שנאכפת בבסיס הנתונים, טרנזקציה שומרת עדכון ורשומת Audit יחד, ו-Execution Plan זמין לבדיקת הביצועים (החלטה 1).

כל אינדקס נוסף בגלל תרחיש מסוים, ונמדד עם Execution Plan לפני ואחרי על 100,000 הפניות:

| תרחיש | אינדקס | logical reads לפני → אחרי |
|---|---|---|
| ספירת הפניות לפי סטטוס, בכל רשימה מסוננת | `IX_Requests_Status_CreatedAt` | 707 → 38 |
| מיון ברירת המחדל (מהחדש לישן) וטווח תאריכים | `IX_Requests_CreatedAt` | טווח: 534 → 74 |
| סינון לפי ארגון, ורשימת שמות הארגונים | `IX_Requests_OrganizationName` | 3,682 → 669 |
| סינון לפי מטפל, עם סטטוס או בלעדיו, ורשימת שמות המטפלים | `IX_Requests_AssignedTo_Status` | 3,682 → 135 |
| היסטוריית פנייה, מהחדש לישן | `IX_StatusHistory_RequestId_ChangedAt` | 1,459 → 15 |

- **החיפוש הטקסטואלי** מחפש טקסט בכל מקום בשדה (`LIKE '%...%'`), ולכן אינדקס רגיל לא עוזר לו. זו הפעולה האיטית ביותר במערכת. ההשוואה נעשית בהשוואה בינארית על אותיות קטנות, שמהירה בערך פי 5 מה-Collation של בסיס הנתונים (החלטה 21).
- כל אינדקס מאט כל כתיבה, ולכן אין אינדקסים מעבר לתרחישים שנמדדו.

הפירוט: [database-design.md](docs/database-design.md#אינדקסים) והמדידות, כולל ה-Plans: [performance/README.md](docs/performance/README.md).

## Concurrency: עדכון סטטוס
המטרה: כששני משתמשים מעדכנים את אותה פנייה, רק אחד מצליח, והשני מקבל `409` במקום לדרוס את השינוי (Lost Update).

1. כל פנייה ב-API כוללת `rowVersion`. SQL Server משנה אותו בכל עדכון של השורה.
2. הלקוח שולח בעדכון את ה-`rowVersion` שקיבל, יחד עם הסטטוס החדש ושם המעדכן.
3. השרת טוען את הפנייה ומשווה. אם ה-`rowVersion` שונה, מישהו עדכן אותה בינתיים, והתשובה היא `409`.
4. גם אם שתי בקשות עוברות את ההשוואה באותו רגע, EF Core מוסיף לפקודה `WHERE RowVersion = @original`. רק ה-`UPDATE` הראשון מוצא את השורה, והשני מקבל `409`. ההגנה נאכפת בבסיס הנתונים, ולא רק בקוד או בממשק.
5. הסטטוס, `UpdatedAt` ורשומת ההיסטוריה נשמרים בטרנזקציה אחת. עדכון שנכשל לא משאיר רשומת היסטוריה.

| מצב | תשובה |
|---|---|
| העדכון נשמר | `200` עם הפנייה המעודכנת, כולל `rowVersion` ו-`updatedAt` חדשים |
| `rowVersion` ישן | `409` עם הפנייה כפי שהיא עכשיו (`currentRequest`) |
| הפנייה לא קיימת | `404` |
| מעבר סטטוס לא מותר | `400` עם `currentStatus` ו-`allowedStatuses` |
| קלט לא תקין | `400` עם השדה השגוי |

דוגמה: אותו עדכון נשלח פעמיים עם אותו `rowVersion`. הראשון הצליח, והשני קיבל:
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "The request was changed by someone else.",
  "status": 409,
  "detail": "Review the current request and try again.",
  "traceId": "00-e8f124156841a38a4b5c3dabb2104fa7-4c267417729e3c92-00",
  "currentRequest": {
    "id": 8,
    "title": "בקשה לעדכון דוח חודשי",
    "organizationName": "מעיין מחשוב",
    "status": "InProgress",
    "priority": "Medium",
    "assignedTo": null,
    "createdAt": "2026-06-12T07:37:35Z",
    "updatedAt": "2026-12-06T00:36:59.0299595Z",
    "rowVersion": "AAAAAAAG3dE="
  }
}
```

**ב-Angular:** השורה מקבלת את `currentRequest` ומודגשת, ומוצגת הודעה שמבקשת לבחור שוב. אין שליחה חוזרת אוטומטית, כי רק המשתמש יכול להחליט אם השינוי שלו עדיין נכון.

החלטות 8, 9, 10 ו-18 ב-[decisions.md](docs/decisions.md). בדיקות: [StatusUpdateTests.cs](tests/Api.Tests/Integration/StatusUpdateTests.cs), כולל שני עדכונים מקבילים עם אותו `rowVersion`.

## עדכון Bulk
`POST /requests/bulk-status` מעביר עד 100 פניות לאותו סטטוס.

**Partial Success:** כל פנייה מקבלת תוצאה משלה, ופנייה שנכשלה לא מבטלת את האחרות. Conflict הוא מצב צפוי במערכת עם כמה משתמשים, ובגישת All-or-Nothing פנייה אחת שהשתנתה הייתה מכשילה 99 פניות תקינות. הלקוח יודע בדיוק אילו פניות נכשלו ולמה, ויכול לנסות שוב רק אותן (החלטה 2).

- **בדיקת הבקשה כולה קודם:** רשימה ריקה, יותר מ-100 פניות, מזהה כפול או `rowVersion` לא תקין מחזירים `400`, ואף פנייה לא מתעדכנת.
- **כל פנייה נבדקת בדיוק כמו בעדכון בודד,** באותו סדר: קיימת, `rowVersion` עדכני, ומעבר מותר.
- **שמירה אחת:** כל הפניות שעברו את הבדיקה נשמרות ב-`SaveChanges` אחד, בטרנזקציה אחת. אם משתמש אחר עדכן חלק מהן בין הטעינה לשמירה, שאילתה אחת מוצאת את כולן, הן מסומנות `Conflict` ויוצאות מהשמירה, והשאר נשמרות שוב (החלטה 11).
- **התשובה תמיד `200`,** עם `succeeded`, `failed` ותוצאה לכל פנייה, בסדר שבו נשלחו.

| `outcome` | משמעות | שדות נוספים |
|---|---|---|
| `Updated` | נשמרה | `request`: הפנייה המעודכנת |
| `NotFound` | לא קיימת | – |
| `Conflict` | השתנתה מאז שהלקוח קרא אותה | `request`: הפנייה כפי שהיא עכשיו |
| `InvalidTransition` | המעבר לא מותר מהסטטוס הנוכחי | `currentStatus`, `allowedStatuses` |

דוגמה: ארבע פניות ל-`InProgress`. פנייה תקינה, מזהה שלא קיים, פנייה עם `rowVersion` ישן ופנייה שכבר `Completed`:
```json
{
  "succeeded": 1,
  "failed": 3,
  "results": [
    {
      "id": 20,
      "outcome": "Updated",
      "request": {
        "id": 20,
        "title": "בירור בנושא היקף משרה",
        "organizationName": "זית חינוך",
        "status": "InProgress",
        "priority": "Low",
        "assignedTo": "שרה גולדברג",
        "createdAt": "2024-12-25T09:00:19Z",
        "updatedAt": "2026-12-06T00:37:00.0000047Z",
        "rowVersion": "AAAAAAAG3dI="
      }
    },
    { "id": 999999, "outcome": "NotFound" },
    {
      "id": 8,
      "outcome": "Conflict",
      "request": {
        "id": 8,
        "title": "בקשה לעדכון דוח חודשי",
        "organizationName": "מעיין מחשוב",
        "status": "InProgress",
        "priority": "Medium",
        "assignedTo": null,
        "createdAt": "2026-06-12T07:37:35Z",
        "updatedAt": "2026-12-06T00:36:59.0299595Z",
        "rowVersion": "AAAAAAAG3dE="
      }
    },
    { "id": 1, "outcome": "InvalidTransition", "currentStatus": "Completed", "allowedStatuses": [] }
  ]
}
```

החלטות 2 ו-11 ב-[decisions.md](docs/decisions.md). בדיקות: [BulkStatusUpdateTests.cs](tests/Api.Tests/Integration/BulkStatusUpdateTests.cs).

## Cache ו-Invalidation
**מה נשמר:** הסיכום של `GET /requests/summary` (ספירה לפי סטטוס ולפי עדיפות), ב-`IMemoryCache` של השרת ([RequestSummaryCache.cs](src/Infrastructure/Requests/RequestSummaryCache.cs)).

**למה הסיכום:**
- זו הקריאה הכבדה ביותר ביחס לתוצאה: שתי שאילתות `GROUP BY` על כל 100,000 הפניות, בכל טעינה של המסך.
- התוצאה זהה לכל המשתמשים, ומשתנה רק כשסטטוס משתנה. לכן יש מפתח אחד קבוע, וה-Invalidation פשוט ואמין.

**Expiration:** Absolute Expiration של 60 שניות. זו רשת ביטחון לשינויים שלא עוברים דרך ה-API של השרת הזה, כמו Seed מחדש או מופע שרת אחר.

**Invalidation:**
- כל עדכון סטטוס שנשמר, בודד או Bulk, מוחק את הסיכום מה-Cache מיד אחרי השמירה. הבקשה הבאה מחשבת אותו מחדש. ב-Bulk יש מחיקה אחת לכל הבקשה, ורק אם לפחות פנייה אחת נשמרה.
- **סיכום שחושב בזמן עדכון לא נשמר:** לפני החישוב נלקח Token, והעדכון מבטל אותו. כך תוצאה שהתחילה לפני העדכון והסתיימה אחריו לא נכנסת ל-Cache.
- נבדק: הסיכום משתנה מיד אחרי עדכון, בלי להמתין ל-Expiration.

**מה לא נשמר ב-Cache, ולמה:**
- **רשימת הפניות:** לכל שילוב של מסננים, חיפוש, מיון ועמוד יש מפתח אחר, ועדכון אחד משפיע על הרבה מהם. ה-Invalidation היה מסובך, והרשימה כבר נעזרת באינדקסים ומחזירה דף אחד.
- **היסטוריה:** נשלפת לפנייה אחת דרך האינדקס, ב-18 logical reads בסך הכול.

**כמה מופעי שרת (Scale-out):** לכל מופע יש Cache משלו בזיכרון, ועדכון מבטל רק את ה-Cache של המופע שטיפל בו. מופע אחר יכול להחזיר סיכום ישן עד דקה. ההתאמה הנדרשת:
- **Cache משותף**, למשל Redis דרך `HybridCache`, כך שכל המופעים קוראים ומבטלים את אותו ערך.
- או **שידור ה-Invalidation** לכל המופעים, למשל ב-Redis Pub/Sub.

השינוי נעשה רק ב-`RequestSummaryCache`, כי השירותים לא מכירים את פרטי ה-Cache.

החלטות 14 ו-19 ב-[decisions.md](docs/decisions.md). בדיקה: [SummaryCacheTests.cs](tests/Api.Tests/Integration/SummaryCacheTests.cs).

## החלטות טכנולוגיות
שתי ההחלטות שהשפיעו על כל המערכת. ההחלטות על Concurrency, Bulk ו-Cache מוסברות בפרקים שלמעלה.

### SQL Server עם EF Core
**ההחלטה:** בסיס נתונים יחסי, SQL Server (LocalDB בפיתוח), עם Entity Framework Core ו-Migrations.

**למה:**
- המודל יחסי: פניות, וטבלת היסטוריה שקשורה אליהן.
- `rowversion` מובנה נותן Optimistic Concurrency שנאכפת בבסיס הנתונים עצמו, בלי קוד שמעדכן גרסה.
- טרנזקציה שומרת את עדכון הסטטוס ואת רשומת ה-Audit יחד.
- Execution Plan זמין, ולכן אפשר למדוד את האינדקסים ולמצוא את צוואר הבקבוק.
- EF Core מתרגם את הסינון, המיון והדפדוף ל-SQL עם פרמטרים, ומוסיף את בדיקת ה-`RowVersion` לכל `UPDATE`.

**חלופות שנשקלו:**
- **MongoDB:** גמישות סכמה שלא נדרשת כאן, ועדכון אטומי של פנייה ושל ההיסטוריה שלה מורכב יותר.
- **SQLite או EF Core InMemory:** פשוטים להרצה, אבל לא מנהלים `rowversion` כמו SQL Server. לכן בדיקת Concurrency עליהם לא מוכיחה דבר.

### Offset Pagination
**ההחלטה:** דפדוף בצד השרת עם `OFFSET ... FETCH`, ספירה כוללת ב-`COUNT`, ו-`Id` כמיון משני בכל מיון.

**למה:**
- המשתמש יכול לעבור לכל עמוד, ורואה את מספר העמודים ואת מספר הפניות הכולל.
- מיון לפי שלושה שדות, בשני הכיוונים, נשאר פשוט.
- `Id` כמיון משני שומר על סדר יציב, כך שפנייה לא מופיעה בשני עמודים.
- העמוד העמוק נמדד: העמוד האחרון מתוך 5,000 נטען ב-42ms ובכ-1MB זיכרון, כי השאילתה ממיינת רק את המזהים.

**חלופה שנשקלה:**
- **Keyset (Cursor) Pagination:** מהירה יותר בעמודים עמוקים, אבל לא מאפשרת לעבור לעמוד מסוים או להציג את מספר העמודים, ומסבכת מיון לפי שדה שהמשתמש בוחר.

### כל ההחלטות
כל החלטה מתועדת ב-[decisions.md](docs/decisions.md) עם הנימוקים והחלופות:

| # | החלטה | חלופה עיקרית שנדחתה |
|---|---|---|
| 1 | SQL Server כבסיס הנתונים | MongoDB, SQLite |
| 2 | עדכון Bulk בגישת Partial Success | All-or-Nothing |
| 3 | טעינת נתוני הבדיקה עם `SqlBulkCopy` | `AddRange` ו-`SaveChanges` |
| 4 | Offset Pagination | Keyset Pagination |
| 5 | חיפוש טקסטואלי עם `LIKE` | Full-Text Search |
| 6 | סיכום על כלל הפניות | סיכום לפי המסננים של הרשימה |
| 7 | אכיפת `CancellationToken` בזמן ה-Build | בדיקה ידנית ב-Code Review |
| 8 | מודל מעברי הסטטוס בטבלה אחת ב-Domain | State Machine או ספרייה |
| 9 | Optimistic Concurrency עם `RowVersion` | Pessimistic Locking, ETag, `UpdatedAt` |
| 10 | רישום Audit באותה טרנזקציה, מתוך ה-Domain | Trigger, רישום בשירות |
| 11 | עדכון Bulk בשמירה אחת | `SaveChanges` לכל פנייה |
| 12 | טיפול גלובלי בשגיאות עם ה-Middleware המובנה | Middleware משלנו |
| 13 | Logging מובנה ללא מידע רגיש | Serilog |
| 14 | Cache בזיכרון לסיכום, עם Invalidation מפורש | Redis, Expiration בלבד |
| 15 | Angular: שירות אחד ל-API ו-Proxy בפיתוח | CORS ב-API |
| 16 | רשימת הפניות: זרם RxJS אחד | `subscribe` בכל פעולה |
| 17 | חיפוש תוך כדי הקלדה עם Debounce של 300ms | כפתור "חפש" |
| 18 | עדכון סטטוס: השורה מתעדכנת מתשובת השרת, ו-409 מחזיר את ההחלטה למשתמש | שליחה חוזרת אוטומטית, טעינת הדף מחדש |
| 19 | סיכום והיסטוריה נטענים מהשרת מחדש כשהנתונים משתנים | עדכון מקומי של המספרים |
| 20 | בדיקות Integration מול SQL Server אמיתי | EF Core InMemory, SQLite |
| 21 | חיפוש בהשוואה בינארית על אותיות קטנות | שינוי ה-Collation של העמודות |
| 22 | סינון לפי שם עם הצעות, וכפתור עדכון שתמיד עונה | הצעות לפי תחילת השם, כפתור מושבת |

## מגבלה ידועה ושיפור אפשרי
### המגבלה: החיפוש הטקסטואלי עובר על כל השורות
החיפוש מוצא טקסט בכל מקום ב-`Title` וב-`OrganizationName` (`LIKE '%...%'`). אינדקס רגיל לא עוזר לחיפוש כזה, ולכן כל חיפוש משווה את כל 100,000 השורות.

- **היום:** אחרי השיפור של F4, חיפוש "ברק" נענה ב-107ms (חציון), וחיפוש בלי תוצאות ב-449ms. לפני השיפור: 495ms ו-1,367ms.
- **המגבלה:** הזמן גדל בקצב של הטבלה. בהיקפים גדולים בהרבה, הפתרון הוא מנוע חיפוש ייעודי (Full-Text Search בגרסת SQL Server שתומכת בו, או מנוע חיצוני), בתנאי שמוותרים על חיפוש באמצע מילה.

הפירוט: [performance/README.md](docs/performance/README.md#bottleneck-ושיפור-החיפוש-הטקסטואלי), והחלטה 21.

### השיפור: `Id DESC` במפתח האינדקסים
ה-API ממיין לפי `CreatedAt DESC, Id DESC`. מפתח של אינדקס לא ייחודי מסתיים ב-`Id` בסדר **עולה**, ולכן הסדר שלו לא תואם את הסדר של ה-API:
- שאילתת הדף לפי סטטוס לא משתמשת ב-`IX_Requests_Status_CreatedAt`, וסורקת את `IX_Requests_CreatedAt` (464 reads). בבדיקה ישירה, כשסדר האינדקס תואם את סדר המיון, השאילתה קוראת 2 דפים בלבד.
- בשאילתת הדף לפי מטפל, SQL Server בוחר Plan עם מיון, ש-70ms במקום 5ms.

**ההצעה:** להוסיף `Id DESC` למפתח של `IX_Requests_Status_CreatedAt`, ולהוסיף `CreatedAt DESC, Id DESC` ל-`IX_Requests_AssignedTo_Status`, ב-Migration, ולמדוד שוב. זה לא בוצע: השאילתות האלה כבר נענות תוך 77ms לכל היותר, והשינוי נוגע בכמה אינדקסים, כך שהתועלת קטנה ביחס לשינוי.

הפירוט: [performance/README.md](docs/performance/README.md#שיפורים-אפשריים-נוספים).

### מגבלות ושיפורים נוספים
- **`changedBy` נשלח מהלקוח:** אין במערכת הזדהות, ולכן השם שנשמר בהיסטוריה הוא השם שהמשתמש הקליד. במערכת עם הזדהות הוא יילקח מהמשתמש המחובר (החלטה 10).
- **ה-Cache בזיכרון של כל מופע שרת:** עם כמה מופעים, סיכום יכול להיות ישן עד דקה. ההתאמה מתוארת בפרק Cache ו-Invalidation.
- **מיון לפי `Title` ולפי `Priority` לא נמדד:** מדדי הביצועים נעשו על מיון לפי `CreatedAt`, שהוא ברירת המחדל וכיסוי האינדקסים שלו מתועד. מיון לפי השדות האחרים נתמך ובדוק פונקציונלית, אך זמנו לא נמדד.
- **Bulk קיים ב-API בלבד:** ה-Angular מעדכן סטטוס לפנייה אחת. הדרישה הייתה ל-Endpoint, ולכן לא נוסף לו מסך.
- **רשימות השמות להצעות בסינון** נשלפות בכל טעינה של המסך. הן משתנות רק כשנוספים נתונים, ולכן אפשר לשמור גם אותן ב-Cache.

## שימוש בכלי AI
**הכלים:** Claude לתכנון והתייעצות, ו-Claude Code לכתיבת קוד ותיעוד, במצב שמבקש אישור לפני כל עריכת קובץ וכל פקודה. ההנחיות לכלי נמצאות ב-[CLAUDE.md](CLAUDE.md) ומפנות לכללי העבודה ב-[RULES.md](docs/RULES.md).

**אופן העבודה בכל משימה:**
1. ה-AI כתב אפיון, תוכנית מימוש ותוכנית בדיקות, והמפתחת אישרה אותם לפני כתיבת הקוד.
2. ה-AI כתב את הקוד והבדיקות, והריץ Build, בדיקות ובדיקות בדפדפן מול 100,000 הפניות.
3. המפתחת סקרה את השינויים, הריצה את `dotnet test` בעצמה, ואישרה כל Commit.

**באילו חלקים נעשה שימוש:** פירוק הדרישות למשימות, קוד השרת וה-Angular, בדיקות היחידה וה-Integration, סקריפטי המדידה והתיעוד.

**מה נבדק או שונה ידנית, דוגמאות:**
- **בדיקה ידנית של המסך** מצאה חמש נקודות שהבדיקות האוטומטיות לא תפסו, ביניהן סינון לפי שם שדרש שם מלא, וכפתור "עדכן" מושבת שלא הסביר למה. כולן תוקנו (החלטה 22).
- **הצעות שנדחו:** הצעות שמות לפי תחילת השם בלבד, והשוואה בינארית בלי `LOWER`, שלא הייתה מוצאת "ABC" כשמחפשים "abc".
- **סקירות קוד** אחרי Epics C, D ו-E מצאו, בין השאר, דף עמוק שדרש כ-80MB זיכרון ב-SQL Server, ביטול בקשה שנרשם כשגיאה 500, ועדכון סטטוס שהודעת התוצאה שלו לא הוצגה אחרי מעבר עמוד. כולם תוקנו.
- **הוספת חבילות** נעשתה רק אחרי אישור, ולכלי לא הועברו סודות או מידע רגיש.

הפירוט לכל משימה: [ai-usage.md](docs/ai-usage.md).

## הערות הרצה
- **`/api` קיים רק בסביבת הפיתוח:** ה-Angular פונה ל-`/api`, ו-[proxy.conf.json](client/proxy.conf.json) של `ng serve` מעביר את הבקשות ל-`http://localhost:5026` ומסיר את הקידומת. בהתקנה אמיתית, שרת ה-Web שמגיש את ה-Angular צריך להעביר את `/api` ל-API באותו אופן.
- **פרופיל `http`:** ה-API כולל `UseHttpsRedirection`. בפרופיל `http` אין פורט HTTPS, ולכן בהפעלה מופיעה אזהרה `Failed to determine the https port for redirect`, והבקשות נענות ב-HTTP כרגיל. הפרופיל `https` מאזין גם ב-`https://localhost:7251`.

## תיעוד
| מסמך | תוכן |
|---|---|
| [docs/planning.md](docs/planning.md) | תכנון העבודה: Epics, משימות, תלויות, מאמץ ומיפוי לסעיפי המבדק |
| [docs/tasks/](docs/tasks/) | לכל משימה: אפיון, תוכנית מימוש ותוכנית בדיקות עם התוצאות בפועל |
| [docs/database-design.md](docs/database-design.md) | מודל הנתונים, ו[האינדקסים](docs/database-design.md#אינדקסים) עם הסיבה לכל אחד |
| [docs/performance/](docs/performance/README.md) | Execution Plans לפני ואחרי, Bottleneck ושיפור |
| [docs/decisions.md](docs/decisions.md) | החלטות טכנולוגיות וחלופות |
| [docs/RULES.md](docs/RULES.md) | כללי העבודה בפרויקט |
| [docs/ai-usage.md](docs/ai-usage.md) | השימוש בכלי AI, ומה נבדק או שונה ידנית |
