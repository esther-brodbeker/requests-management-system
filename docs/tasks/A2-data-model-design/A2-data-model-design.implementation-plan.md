# A2 – תוכנית מימוש

**סטטוס:** הושלם

## תוצרים
- [database-design.md](../../database-design.md): טבלאות, טיפוסים, החלטות ואינדקסים.
- [decisions.md](../../decisions.md): SQL Server ו-Bulk בגישת Partial Success.
- [planning.md](../../planning.md), [RULES.md](../../RULES.md), [ai-usage.md](../../ai-usage.md) ו-README.
- קומיט `3052849`.

## החלטות עיקריות (פירוט מלא ב-database-design.md)
| החלטה | נימוק בקצרה |
|---|---|
| Status ו-Priority כ-`tinyint` + Enum | קטנים ומהירים לאינדוקס ולסינון |
| `rowversion` לבקרת Concurrency | בסיס הנתונים מעדכן אותו, אי אפשר לשכוח |
| Id כ-`int IDENTITY` ולא GUID | מפתח עולה, ללא פיצול דפים |
| תאריכים ב-UTC (`datetime2`) | אחידות בין שרתים ואזורי זמן |
| היסטוריה בטבלה נפרדת, Append-only | Audit אמין שלא משתנה בדיעבד |
| שישה אינדקסים התחלתיים | רק לתרחישים המרכזיים; כל אינדקס מייקר כתיבה |
