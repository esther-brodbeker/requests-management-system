# G4 – תוכנית בדיקות

**סטטוס:** הושלם

## בדיקות
| # | בדיקה | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | פרטי המאגר בלי התחברות | `private: false` | ✅ ה-API הציבורי של GitHub, בלי הזדהות: `private: false`, `visibility: public`, `default_branch: main` |
| 2 | הענף `main` ב-GitHub | אותו commit כמו העותק המקומי | ✅ `494d853` גם ב-GitHub וגם בעותק המקומי |
| 3 | שלמות ההגשה | קוד ה-API וה-Angular, הבדיקות, ה-Migrations ומסמכי `docs/` נמצאים במאגר | ✅ 229 קבצים: `src/` (Api, Application, Domain, Infrastructure), `client/`, `tests/Api.Tests`, 3 קבצי Migrations, ו-`docs/` עם התכנון, ההחלטות, הביצועים, השימוש ב-AI ותיקיות המשימות |
| 4 | קישורים ב-README | כולם מובילים לקבצים קיימים | ✅ כל הקבצים שה-README מקשר אליהם נמצאים בעותק שהורד מ-GitHub |
| 5 | חיפוש סודות בקבצי המאגר | אין סיסמאות, מפתחות או מחרוזות חיבור עם שם משתמש וסיסמה | ✅ אין. כל מחרוזות החיבור הן ל-LocalDB עם `Trusted_Connection=True`, וב-README מופיעה רק דוגמה עם `<server>` |
| 6 | `git clone` לתיקייה ריקה | העותק נוצר בלי שגיאות | ✅ 229 קבצים, על `494d853` |
| 7 | שלב 1 ב-README: `--seed` | `Seeding completed`, 100,000 פניות. הרצה חוזרת: `Seeding skipped` | ✅ ה-Migration הורץ על בסיס ריק, ואחריו `Seeding completed: 100000 requests and 172330 history records in 2781 ms`. הרצה חוזרת: `Seeding skipped: the Requests table already contains data` |
| 8 | שלב 2 ב-README: API | `Now listening on: http://localhost:5026`, ו-`totalCount: 100000` | ✅ שתיהן |
| 9 | שלב 3 ב-README: Angular | `npm ci` ו-`npm start` עוברים, המסך מציג את הסיכום ו-20 שורות | ✅ `npm ci` ב-22 שניות, `Local: http://localhost:4200/`. המסך: 100,000 פניות, הסיכום לפי סטטוס ועדיפות, ו-20 שורות ברשימה |
| 10 | `dotnet test` בעותק החדש | כל הבדיקות עוברות | ✅ `dotnet build`: ‏0 שגיאות. `dotnet test`: ‏90 מתוך 90 עברו |
| 11 | `npm test -- --watch=false` בעותק החדש | כל הבדיקות עוברות | ✅ 60 מתוך 60 עברו, ב-8 קבצים |
| 12 | ניקוי | השרתים נעצרו, `RequestsManagement_G4` והתיקייה הזמנית נמחקו, נתוני הפיתוח ללא שינוי | |
