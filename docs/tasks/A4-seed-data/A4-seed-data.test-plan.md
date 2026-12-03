# A4 – תוכנית בדיקות

**סטטוס:** הושלם

## בדיקות אוטומטיות
אין במשימה זו. תשתית הבדיקות מול בסיס נתונים אמיתי תוקם ב-F1.

## בדיקות ידניות (03.12.2026, LocalDB)
| # | בדיקה | תוצאה צפויה | תוצאה בפועל |
|---|---|---|---|
| 1 | `dotnet build` | 0 שגיאות | ✅ 0 אזהרות, 0 שגיאות |
| 2 | הרצה ראשונה של `--seed` על בסיס נתונים ריק | 100,000 פניות, לוג סיום עם זמן ריצה | ✅ 100,000 פניות ו-172,330 רשומות היסטוריה |
| 3 | זמן ריצה | פחות מ-30 שניות | ✅ 3.6 שניות (5.4 שניות בהרצה חוזרת) |
| 4 | הרצה שנייה של `--seed` | לוג "דילוג", מספר הרשומות לא משתנה | ✅ "Seeding skipped", 100,000 פניות |
| 5 | פיזור Status ו-Priority | קרוב לאחוזים שבתוכנית המימוש | ✅ ראו טבלת פיזור |
| 6 | פניות New בלי היסטוריה, ולכל שאר הפניות יש היסטוריה | 0 חריגות | ✅ 0 |
| 7 | `NewStatus` של רשומת ההיסטוריה האחרונה שווה ל-`Status` של הפנייה | 0 חריגות | ✅ 0 |
| 8 | `UpdatedAt >= CreatedAt`, וכל `ChangedAt` בטווח שבין `CreatedAt` ל-`UpdatedAt` | 0 חריגות | ✅ 0 בשתי השאילתות |
| 9 | `RowVersion` קיים לכל הפניות | 0 ערכי NULL | ✅ 0 |
| 10 | דטרמיניזם: מחיקת הנתונים והרצה מחדש | אותו checksum על שתי הטבלאות | ✅ Requests: `584018917`, StatusHistory: `227663632`, זהים בשתי ההרצות |
| 11 | הפעלת ה-Api ללא `--seed` | השרת עולה ומגיב | ✅ `GET /openapi/v1.json` החזיר 200 |
| 12 | `dotnet test` | עובר | בדיקות אוטומטיות מוגדרות במשימות F1–F2 |

## פיזור הנתונים שנוצרו
| שדה | ערך | כמות | אחוז | יעד |
|---|---|---|---|---|
| Status | New | 14,914 | 14.9% | 15% |
| Status | InProgress | 25,038 | 25.0% | 25% |
| Status | Waiting | 14,994 | 15.0% | 15% |
| Status | Completed | 45,054 | 45.1% | 45% |
| Priority | Low | 29,982 | 30.0% | 30% |
| Priority | Medium | 49,994 | 50.0% | 50% |
| Priority | High | 20,024 | 20.0% | 20% |

| מדד | ערך |
|---|---|
| ארגונים שונים | 500 |
| מטפלים שונים | 25 |
| פניות לא משויכות | 7,386 (כמחצית מפניות New) |
| כותרות שונות | 112 |
| טווח CreatedAt | 01.12.2024 – 29.11.2026 |

## שאילתות בקרה
```sql
-- 5. פיזור
SELECT Status, COUNT(*) FROM Requests GROUP BY Status;
SELECT Priority, COUNT(*) FROM Requests GROUP BY Priority;

-- 6. פניות לא-New ללא היסטוריה, או פניות New עם היסטוריה
SELECT COUNT(*) FROM Requests r
WHERE (r.Status <> 0 AND NOT EXISTS (SELECT 1 FROM StatusHistory h WHERE h.RequestId = r.Id))
   OR (r.Status = 0 AND EXISTS (SELECT 1 FROM StatusHistory h WHERE h.RequestId = r.Id));

-- 7. סטטוס אחרון בהיסטוריה מול הסטטוס הנוכחי
SELECT COUNT(*) FROM Requests r
CROSS APPLY (SELECT TOP 1 NewStatus FROM StatusHistory h
             WHERE h.RequestId = r.Id ORDER BY h.ChangedAt DESC, h.Id DESC) last
WHERE last.NewStatus <> r.Status;

-- 8. עקביות תאריכים
SELECT COUNT(*) FROM Requests WHERE UpdatedAt < CreatedAt;
SELECT COUNT(*) FROM StatusHistory h JOIN Requests r ON r.Id = h.RequestId
WHERE h.ChangedAt < r.CreatedAt OR h.ChangedAt > r.UpdatedAt;

-- 9. RowVersion
SELECT COUNT(*) FROM Requests WHERE RowVersion IS NULL;

-- 10. checksum לבדיקת דטרמיניזם
SELECT CHECKSUM_AGG(CHECKSUM(Id, Title, OrganizationName, Status, Priority, AssignedTo, CreatedAt, UpdatedAt))
FROM Requests;
SELECT CHECKSUM_AGG(CHECKSUM(Id, RequestId, PreviousStatus, NewStatus, ChangedAt, ChangedBy))
FROM StatusHistory;
```
