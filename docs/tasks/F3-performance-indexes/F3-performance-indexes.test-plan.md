# F3 – תוכנית בדיקות

**סטטוס:** הושלם

המדידות הורצו עם [measure-indexes.sql](../../performance/measure-indexes.sql) על 100,000 פניות ו-172,330 רשומות היסטוריה. reads הם logical reads, והזמן הוא הטוב מתוך 5 הרצות. הפירוט המלא נמצא ב-[performance/README.md](../../performance/README.md).

## מדידות
| # | תרחיש | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | `GET /requests?status=Waiting`, בלי `IX_Requests_Status_CreatedAt` ואיתו | לפני: סריקה של הטבלה ומיון. אחרי: Seek לפי הסטטוס, כבר בסדר התאריך, וירידה גדולה ב-logical reads | ✅ סה"כ 1,171 → 502 reads, 15 → 6ms. ה-`COUNT`: Index Scan → Index Seek, 707 → 38 reads. שאילתת הדף: אותו Plan לפני ואחרי (סריקה לאחור של `IX_Requests_CreatedAt`, 464 reads), כי המיון `CreatedAt DESC, Id DESC` לא תואם את סדר האינדקס (`Id` בסדר עולה). אומת ב-`INDEX` hint: עם `Id DESC` נקראות 14,994 שורות ונדרש מיון, ועם `Id ASC` נקראים 2 דפים. מתועד כממצא לשיפור |
| 2 | `GET /requests/{id}/history`, בלי `IX_StatusHistory_RequestId_ChangedAt` ואיתו | לפני: סריקה של 172,330 רשומות. אחרי: Seek ישיר לרשומות של הפנייה | ✅ לפני: Clustered Index Scan ו-Sort, 1,462 reads, 43ms. אחרי: Index Seek ו-Key Lookup, בלי מיון, 18 reads, 1ms |
| 3 | הרשימה בלי סינון, בלי `IX_Requests_CreatedAt` ואיתו | אחרי: קריאה של 20 הרשומות הראשונות לפי סדר האינדקס, בלי מיון | ✅ הדף: מיון של 100,000 שורות → סריקה לאחור ועצירה אחרי 20. סה"כ 534 → 287 reads, 101 → 31ms. טווח תאריכים: 534 → 74 reads, 50 → 3ms (Index Seek) |
| 4 | סינון לפי ארגון, בלי `IX_Requests_OrganizationName` ואיתו | אחרי: Seek לשם הארגון | ✅ Clustered Index Scan → Index Seek. 3,682 → 669 reads, 89 → 1ms. רשימת שמות הארגונים: 1,811 → 433 reads, 124 → 39ms |
| 5 | סינון לפי מטפל, בלי `IX_Requests_AssignedTo_Status` ואיתו | אחרי: Seek לשם המטפל | ✅ Index Seek. מטפל: 3,735 → 319 reads. ה-`COUNT` ירד מ-47 ל-2ms, ושאילתת הדף עלתה מ-5 ל-70ms (Plan עם חיבור לאינדקס התאריך ומיון), כך שהסה"כ הוא 54 → 77ms. מתועד כממצא לשיפור. מטפל וסטטוס: 3,682 → 135 reads, 86 → 25ms. רשימת שמות המטפלים: 1,811 → 393 reads, 158 → 76ms |
| 6 | זמן התגובה של ה-API לפעולות 1 ו-2, לפני ואחרי | ירידה בזמן התגובה | ✅ `curl`, הטוב מתוך 5: רשימה לפי סטטוס 38 → 16ms, היסטוריה 51 → 9ms |

## בדיקות סיום
| # | בדיקה | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | כל האינדקסים אחרי הסקריפט | `is_disabled = 0` לכולם | ✅ 7 אינדקסים, כולם `is_disabled = 0` |
| 2 | הנתונים אחרי הסקריפט | 100,000 פניות ו-172,330 רשומות היסטוריה, וספירות לפי סטטוס כמו לפני | ✅ 100,000 / 172,330, Identity 172330. New 14,914, InProgress 25,038, Waiting 14,994, Completed 45,054 |
| 3 | קבצי ה-`.sqlplan` | נפתחים ב-SSMS כתרשים | ✅ 18 קבצים, כולם ShowPlanXML תקין. `2-history.before.sqlplan` נפתח ב-SSMS 22 כתרשים, בלי חיבור לשרת: שתי השאילתות, Clustered Index Scan ו-Sort, והמלצת Missing Index על `RequestId` (Impact 98.9) |
| 4 | `dotnet test` (מורץ על ידי המפתחת) | כל הבדיקות עוברות | ✅ 89 מתוך 89 עברו (כולל בדיקות ה-Integration), 10.2 שניות |
