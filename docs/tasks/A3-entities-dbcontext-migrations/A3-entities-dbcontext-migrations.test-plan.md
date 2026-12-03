# A3 – תוכנית בדיקות

**סטטוס:** הושלם

## בדיקות אוטומטיות
אין במשימה זו. בדיקות מול בסיס נתונים אמיתי ייכתבו ב-F1 ו-F2.

## בדיקות ידניות
| # | בדיקה | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | `dotnet build` | 0 שגיאות | ✅ 0 אזהרות, 0 שגיאות (03.12.2026) |
| 2 | `dotnet ef migrations has-pending-model-changes` | אין שינויים פתוחים | ✅ "No changes have been made to the model since the last migration" |
| 3 | `dotnet ef migrations script`: טיפוסי עמודות | `tinyint`, `datetime2`, `nvarchar(200/100)`, `rowversion` | ✅ תואם |
| 4 | `migrations script`: מפתח זר | `ON DELETE NO ACTION` | ✅ תואם |
| 5 | `migrations script`: אינדקסים | חמשת האינדקסים, `CreatedAt DESC` | ✅ תואם |
| 6 | `dotnet ef database update` מול LocalDB | ה-Migration מוחל ונרשם ב-`__EFMigrationsHistory` | ✅ `20261203150926_InitialCreate` |
| 7 | עמודות בבסיס הנתונים (`sys.columns`) | טיפוסים, אורכים ו-NULL לפי database-design.md | ✅ תואם (`rowversion` מוצג במערכת כ-`timestamp`, שם נרדף) |
| 8 | אינדקסים בבסיס הנתונים (`sys.indexes`) | שני מפתחות ראשיים וחמישה אינדקסים, `CreatedAt DESC` | ✅ תואם |
| 9 | `RowVersion` משתנה בעדכון (INSERT ואז UPDATE בטרנזקציה עם ROLLBACK) | ערך חדש אחרי UPDATE | ✅ הערך השתנה |
| 10 | מחיקת פנייה שיש לה היסטוריה | נחסמת על ידי המפתח הזר | ✅ נחסמה (שגיאה 547) |
| 11 | `dotnet test` | עובר | ✅ פרויקט הבדיקות נבנה ורץ. בדיקות מול בסיס נתונים אמיתי מוגדרות ב-F1–F2 |

בדיקות 9 ו-10 הורצו בתוך טרנזקציה שבוטלה (ROLLBACK), ולכן לא נשארו נתונים בבסיס הנתונים.

## פקודות
```powershell
dotnet ef migrations has-pending-model-changes --project src/Infrastructure --startup-project src/Api
dotnet ef migrations script --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```
