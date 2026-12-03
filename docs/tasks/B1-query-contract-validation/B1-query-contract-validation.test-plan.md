# B1 – תוכנית בדיקות

**סטטוס:** הושלם

## בדיקות אוטומטיות (בדיקות יחידה, ללא בסיס נתונים)
קבצים: `tests/Api.Tests/Requests/RequestQueryParametersTests.cs`, `tests/Api.Tests/Persistence/UtcDateTimeConverterTests.cs`

| # | תרחיש | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | ערכי ברירת מחדל | תקין: page 1, pageSize 20, CreatedAt Desc | ✅ |
| 2 | `pageSize` = 0, ‎-1, 101 | שגיאה על `PageSize` | ✅ 3 מקרים |
| 3 | `pageSize` = 1, 100 | תקין | ✅ 2 מקרים |
| 4 | `page` = 0, 21,474,837, `int.MaxValue` | שגיאה על `Page` | ✅ 3 מקרים |
| 10 | `page` = 21,474,836 עם `pageSize` = 100 | תקין, ומספר הרשומות לדילוג נשאר בטווח של `int` | ✅ |
| 5 | `createdFrom` מאוחר מ-`createdTo` | שגיאה על טווח התאריכים | ✅ |
| 6 | `status` מספרי מחוץ לטווח (9) | שגיאה על `Status` | ✅ |
| 7 | `organizationName` ארוך מ-200 תווים | שגיאה על `OrganizationName` | ✅ |
| 8 | שילוב תקין של כל הפרמטרים | תקין | ✅ |
| 9 | תאריך שנקרא מבסיס הנתונים | מסומן כ-UTC, השעה לא משתנה | ✅ |

## בדיקות ידניות
| # | בדיקה | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | `dotnet build` | 0 אזהרות, 0 שגיאות | ✅ |
| 2 | `dotnet test` (מורץ על ידי המפתחת) | כל הבדיקות עוברות | ✅ 19 מתוך 19 |
| 3 | `dotnet ef migrations has-pending-model-changes` | ההמרה ל-UTC אינה משנה את הסכמה | ✅ "No changes have been made to the model since the last migration" |
| 4 | `GET /requests?page=2147483647&pageSize=100` | 400 עם שגיאה על `Page` | ✅ 400: The field Page must be between 1 and 21474836 |
| 5 | `GET /requests?page=21474836&pageSize=100` | 200 עם רשימה ריקה | ✅ 200, רשימה ריקה, `totalCount` 100,000 |

שאר תשובות ה-HTTP 400 נבדקות מקצה לקצה ב-B2 (בדיקות 10–12).
