# B1 – תוכנית בדיקות

**סטטוס:** הושלם

## בדיקות אוטומטיות (בדיקות יחידה, ללא בסיס נתונים)
קבצים: `tests/Api.Tests/Requests/RequestQueryParametersTests.cs`, `tests/Api.Tests/Persistence/UtcDateTimeConverterTests.cs`

| # | תרחיש | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | ערכי ברירת מחדל | תקין: page 1, pageSize 20, CreatedAt Desc | ✅ |
| 2 | `pageSize` = 0, ‎-1, 101 | שגיאה על `PageSize` | ✅ 3 מקרים |
| 3 | `pageSize` = 1, 100 | תקין | ✅ 2 מקרים |
| 4 | `page` = 0 | שגיאה על `Page` | ✅ |
| 5 | `createdFrom` מאוחר מ-`createdTo` | שגיאה על טווח התאריכים | ✅ |
| 6 | `status` מספרי מחוץ לטווח (9) | שגיאה על `Status` | ✅ |
| 7 | `organizationName` ארוך מ-200 תווים | שגיאה על `OrganizationName` | ✅ |
| 8 | שילוב תקין של כל הפרמטרים | תקין | ✅ |
| 9 | תאריך שנקרא מבסיס הנתונים | מסומן כ-UTC, השעה לא משתנה | ✅ |

## בדיקות ידניות (03.12.2026)
| # | בדיקה | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | `dotnet build` | 0 אזהרות, 0 שגיאות | ✅ |
| 2 | `dotnet test` | כל הבדיקות עוברות | ✅ 12 מתוך 12 |
| 3 | `dotnet ef migrations has-pending-model-changes` | ההמרה ל-UTC אינה משנה את הסכמה | ✅ "No changes have been made to the model since the last migration" |

תשובת ה-HTTP 400 עצמה נבדקת מקצה לקצה ב-B2, כשה-Endpoint קיים.
