# G1 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| קובץ | שינוי |
|---|---|
| `README.md` | נכתב מחדש: הרצה מאפס, גרסאות, מבנה, API, בדיקות וקישורים |
| `client/README.md` | הסבר קצר על הלקוח במקום הטקסט האוטומטי של Angular CLI |

**ללא שינוי בקוד.**

## מקורות המידע ל-README
| נושא | מקור |
|---|---|
| גרסאות .NET וחבילות | קבצי ה-`.csproj` ו-`dotnet-tools.json` |
| גרסאות Angular, RxJS, TypeScript ו-Vitest | `client/package.json` |
| גרסת Node.js נדרשת | ה-`engines` של `@angular/core` 22.3: `^22.22.3 \|\| ^24.15.0 \|\| >=26.0.0` |
| כתובות ופורטים | `src/Api/Properties/launchSettings.json`, `client/proxy.conf.json` |
| מחרוזת החיבור | `src/Api/appsettings.Development.json`. ההחלפה: משתנה הסביבה `ConnectionStrings__DefaultConnection` |
| הכנת בסיס הנתונים | `--seed` ב-`Program.cs` ו-`DatabaseSeeder`: Migrations ואז Seed, רק אם הטבלה ריקה |
| בסיס הנתונים של הבדיקות | `ApiFactory`: `RequestsManagement_Tests` או `REQUESTS_TEST_CONNECTION` |

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **README בעברית, הפקודות והקוד באנגלית** | כמו שאר התיעוד בפרויקט | README באנגלית |
| **פרטי מימוש בקבצים ב-`docs/`, ובאמצעות קישורים** | ה-README נשאר קצר ונוח להרצה, והפרטים כבר מתועדים | העתקת כל ההסברים ל-README |
| **משתנה סביבה להחלפת בסיס הנתונים** | עובד בלי לשנות קבצים בפרויקט ובלי לשמור מחרוזת חיבור אמיתית במאגר | עריכת `appsettings.Development.json` |

## אימות
כל פקודה ב-README תורץ בפועל. הבדיקה של "מאפס" תיעשה מול בסיס נתונים חדש בשם נפרד (`RequestsManagement_G1Check`), דרך משתנה הסביבה שה-README מתעד. כך נבדקות גם ההוראות לבסיס נתונים אחר, ונתוני הפיתוח לא משתנים. בסיס הנתונים הזמני נמחק בסוף הבדיקה.
