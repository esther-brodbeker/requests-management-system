# מערכת ניהול פניות

מערכת לניהול פניות המתקבלות מארגונים ומעסיקים. המשתמשים מאתרים פניות, מסננים, ממיינים ומדפדפים, מעדכנים סטטוס (גם לכמה פניות יחד), צופים בהיסטוריית השינויים של כל פנייה ובנתונים מסכמים. המערכת מיועדת לעבודה של כמה משתמשים במקביל, מעל 100,000 פניות.

- **Backend:** ASP.NET Core Web API ב-.NET 10, עם Entity Framework Core ו-SQL Server.
- **Frontend:** Angular 22.
- כל הסינון, המיון, הדפדוף והחיפוש נעשים בבסיס הנתונים, ולשרת חוזר רק הדף המבוקש.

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

## הערות הרצה
- **`/api` קיים רק בסביבת הפיתוח:** ה-Angular פונה ל-`/api`, ו-[proxy.conf.json](client/proxy.conf.json) של `ng serve` מעביר את הבקשות ל-`http://localhost:5026` ומסיר את הקידומת. בהתקנה אמיתית, שרת ה-Web שמגיש את ה-Angular צריך להעביר את `/api` ל-API באותו אופן.
- **פרופיל `http`:** ה-API כולל `UseHttpsRedirection`. בפרופיל `http` אין פורט HTTPS, ולכן בהפעלה מופיעה אזהרה `Failed to determine the https port for redirect`, והבקשות נענות ב-HTTP כרגיל. הפרופיל `https` מאזין גם ב-`https://localhost:7251`.

## תיעוד
| מסמך | תוכן |
|---|---|
| [docs/planning.md](docs/planning.md) | תכנון העבודה: Epics, משימות, תלויות, מאמץ ומיפוי לסעיפי המבדק |
| [docs/tasks/](docs/tasks/) | לכל משימה: אפיון, תוכנית מימוש ותוכנית בדיקות עם התוצאות בפועל |
| [docs/database-design.md](docs/database-design.md) | מודל הנתונים והאינדקסים |
| [docs/performance/](docs/performance/README.md) | Execution Plans לפני ואחרי, Bottleneck ושיפור |
| [docs/decisions.md](docs/decisions.md) | החלטות טכנולוגיות וחלופות |
| [docs/RULES.md](docs/RULES.md) | כללי העבודה בפרויקט |
| [docs/ai-usage.md](docs/ai-usage.md) | השימוש בכלי AI, ומה נבדק או שונה ידנית |
