# B1 – DTOs, Mapping, Validation לפרמטרי שליפה והגבלת Page Size

**סטטוס:** הושלם
**סעיף במבדק:** §1, §10 | **תלות:** A3 | **מאמץ משוער:** 2 שעות

## מטרה
להגדיר את חוזה השליפה של ה-API: מבנה הבקשה (פרמטרים), מבנה התשובה (DTOs) והכללים לבדיקת הקלט. המשימות B2–B5 נשענות על החוזה הזה.

## דרישות מהמבדק (§1, §10)
| דרישה | איך היא מתקיימת במשימה |
|---|---|
| "החזרת DTOs ולא ישויות DB ישירות" | `RequestDto` ו-`PagedResult<T>`. ה-Entities אינם יוצאים מהשרת |
| "הגבלת Page Size ו-Validation לפרמטרים" | `PageSize` בין 1 ל-100 (ברירת מחדל 20), `Page` בין 1 ל-21,474,836, ובדיקה של כל שאר הפרמטרים |
| "DTOs / Models / Mapping באופן ברור" (§10) | Mapping אחד במקום אחד, כ-Projection שמתורגם ל-SQL |
| "Validation עקבי" (§10) | כל שגיאת קלט מחזירה 400 במבנה ProblemDetails אחיד, עם פירוט לכל שדה |

## פרמטרי השליפה
| פרמטר | סוג | כלל |
|---|---|---|
| `page` | int | 1–21,474,836, ברירת מחדל 1 |
| `pageSize` | int | 1–100, ברירת מחדל 20 |
| `status` | enum | New, InProgress, Waiting, Completed |
| `priority` | enum | Low, Medium, High |
| `organizationName` | string | עד 200 תווים |
| `assignedTo` | string | עד 100 תווים |
| `createdFrom`, `createdTo` | DateTime | אם שניהם קיימים: `createdFrom` ≤ `createdTo` |
| `search` | string | עד 200 תווים (המימוש ב-B3) |
| `sortBy` | enum | CreatedAt, Priority, Title. ברירת מחדל CreatedAt |
| `sortDirection` | enum | Asc, Desc. ברירת מחדל Desc |

## תשובה
- `PagedResult<RequestDto>`: `items`, `page`, `pageSize`, `totalCount`, `totalPages`.
- `RequestDto`: כל שדות הפנייה. `RowVersion` מוחזר כמחרוזת Base64, כדי שהלקוח יוכל לשלוח אותו בעדכון (C2).
- Status ו-Priority מוחזרים כשמות (`"InProgress"`) ולא כמספרים.
- תאריכים מוחזרים ב-UTC עם הסיומת `Z`.

## לא נכלל
- ה-Endpoint ושאילתת הסינון והמיון (B2), החיפוש (B3), ה-Aggregations (B4).

## קריטריוני קבלה
- `dotnet build` עובר ללא אזהרות.
- בדיקות יחידה לכללי ה-Validation עוברות.
- תאריך שנקרא מבסיס הנתונים מסומן כ-UTC.
