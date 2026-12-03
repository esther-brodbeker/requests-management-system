# A3 – Entities, DbContext ו-Migrations, כולל RowVersion

**סטטוס:** הושלם
**סעיף במבדק:** §2 | **תלות:** A2 | **מאמץ משוער:** 2 שעות

## מטרה
לממש בקוד את מודל הנתונים שתוכנן ב-A2, וליצור את ה-Migration הראשון.

## דרישות
- Enums `RequestStatus` ו-`RequestPriority` שנשמרים כ-`tinyint`.
- Entities `Request` ו-`StatusHistory` לפי [database-design.md](../../database-design.md).
- `RowVersion` כעמודת `rowversion` שמשמשת לבקרת Concurrency.
- `AppDbContext` ב-Infrastructure, רשום ב-DI כ-Scoped (RULES.md §4).
- המפתחות הראשיים וחמשת האינדקסים מהתכנון, כולל `CreatedAt DESC`.
- שינוי הסכמה דרך Migration בלבד (RULES.md §6).
- ללא סודות ב-connection string.

## לא נכלל
- Seeding (A4), Endpoints (B ו-C), בדיקות אוטומטיות (F1 ו-F2).

## קריטריוני קבלה
- `dotnet build` עובר.
- ה-SQL של ה-Migration תואם את database-design.md.
- `dotnet ef database update` יוצר את הטבלאות ב-LocalDB.
