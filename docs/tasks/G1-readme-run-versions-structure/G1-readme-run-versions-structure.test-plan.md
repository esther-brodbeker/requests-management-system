# G1 – תוכנית בדיקות

**סטטוס:** הושלם

## בדיקות
| # | בדיקה | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | פקודת ה-Seed מול בסיס נתונים חדש (`RequestsManagement_G1Check`, דרך `ConnectionStrings__DefaultConnection`) | בסיס הנתונים נוצר, 100,000 פניות, וההודעה שה-README מתאר | ✅ `Seeding completed: 100000 requests and 172330 history records in 8518 ms` |
| 2 | הרצה חוזרת של ה-Seed | לא נוספים נתונים, והודעה שה-Seed דולג | ✅ `Seeding skipped: the Requests table already contains data` |
| 3 | הפעלת ה-API לפי ה-README | `GET /requests?pageSize=1` מחזיר 200 | ✅ 200, ‏`totalCount` 100,000. גם `/openapi/v1.json` מחזיר 200 |
| 4 | `npm ci` ו-`npm start` לפי ה-README | המסך נפתח ב-`http://localhost:4200` ומציג את הרשימה והסיכום | ✅ `npm ci` הצליח (41.8 שניות), `npm start` עלה ב-`http://localhost:4200/`. במסך 20 שורות, "עמוד 1 מתוך 5,000 · 100,000 פניות", וסיכום של 100,000 |
| 5 | `dotnet test` ובדיקות ה-Angular, בפקודות שב-README | עוברות | ✅ Angular: ‏8 קבצים, 60 בדיקות עברו. `dotnet test --filter "Category!=Integration"`: ‏79 עברו. `dotnet test` המלא: ‏90 מתוך 90 עברו |
| 6 | הגרסאות בטבלה | תואמות את `.csproj`, `package.json` ו-`dotnet-tools.json` | ✅ כל הגרסאות תואמות |
| 7 | הקישורים ב-README וב-`client/README.md` | כל קישור מוביל לקובץ קיים | ✅ 11 קישורים ב-README ו-2 ב-`client/README.md`, כולם לקבצים קיימים |
| 8 | ניקוי | `RequestsManagement_G1Check` נמחק, ונתוני הפיתוח לא השתנו | ✅ בסיס הנתונים הזמני נמחק. בפיתוח: 100,000 פניות, 172,330 רשומות היסטוריה (Identity ‏172330), אותה התפלגות לפי סטטוס, ואין אינדקסים מושבתים |
