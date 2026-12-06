# G2 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| קובץ | שינוי |
|---|---|
| `README.md` | חמישה פרקים חדשים אחרי "ה-API": שליפת נתונים, בסיס הנתונים והאינדקסים, Concurrency, Bulk ו-Cache |

**ללא שינוי בקוד.**

## מקורות המידע
| פרק | מקור במימוש | החלטות | בדיקות |
|---|---|---|---|
| שליפת נתונים | `RequestQueryService`, `RequestQueryParameters` | 4, 5, 6 | `RequestQueryTests` |
| בסיס נתונים ואינדקסים | `AppDbContext`, `docs/database-design.md`, `docs/performance/README.md` | 1, 21 | מדידות F3 ו-F4 |
| Concurrency | `RequestCommandService.UpdateStatusAsync`, `Request.TryChangeStatus`, `RequestsController` | 8, 9, 10, 18 | `StatusUpdateTests` |
| Bulk | `RequestCommandService.BulkUpdateStatusAsync`, `BulkUpdateStatusRequest`, `BulkUpdateStatusResponse` | 2, 11 | `BulkStatusUpdateTests` |
| Cache | `RequestSummaryCache` | 14, 19 | `SummaryCacheTests` |

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **הפרקים ב-README** | §11 מבקש את ההסברים כחלק מתיעוד הפתרון, וה-README הוא המקום הראשון שהבודק קורא | מסמך נפרד ב-`docs/` |
| **הסבר של "איך זה עובד", וקישור להחלטות** | ה-README נשאר קצר, וכל החלטה כתובה במקום אחד בלבד | העתקת הנימוקים והחלופות מ-`decisions.md` |
| **דוגמאות מתשובות אמיתיות** | הבודק רואה בדיוק מה הלקוח מקבל, והדוגמה בטוח תואמת את הקוד | דוגמאות שנכתבו ידנית |

## אימות
- כל טענה נבדקת מול הקוד: גודל הדף המרבי, המספר המרבי של פניות ב-Bulk, זמן ה-Expiration, שמות השדות והתוצאות.
- דוגמאות התשובות (`409` ו-Bulk) נלקחות מקריאות אמיתיות ל-API מול בסיס הנתונים של הפיתוח.
- לפני הקריאות נשמרים המצב של הפניות שמשתנות ומספר הרשומה האחרונה בהיסטוריה. אחרי הקריאות הפניות מוחזרות למצבן, הרשומות החדשות נמחקות וה-Identity מוחזר.
- נבדקים כל הקישורים החדשים.
