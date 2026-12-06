# תכנון מודל הנתונים

## טבלאות

### Requests
| עמודה | סוג | הערות |
|---|---|---|
| Id | int, IDENTITY | מפתח ראשי (Clustered). רץ בסדר עולה ולכן מונע פיצול דפים בהכנסות |
| Title | nvarchar(200), NOT NULL | כותרת הפנייה |
| OrganizationName | nvarchar(200), NOT NULL | שם הארגון או העסק |
| Status | tinyint, NOT NULL | New=0, InProgress=1, Waiting=2, Completed=3 |
| Priority | tinyint, NOT NULL | Low=0, Medium=1, High=2 |
| AssignedTo | nvarchar(100), NULL | שם או מזהה המטפל. NULL כשלא שויך |
| CreatedAt | datetime2, NOT NULL | נשמר ב-UTC |
| UpdatedAt | datetime2, NOT NULL | נשמר ב-UTC, מתעדכן בכל שינוי |
| RowVersion | rowversion, NOT NULL | בקרת Concurrency, מתעדכן אוטומטית בבסיס הנתונים |

### StatusHistory
| עמודה | סוג | הערות |
|---|---|---|
| Id | bigint, IDENTITY | מפתח ראשי. טבלה שגדלה עם כל שינוי סטטוס |
| RequestId | int, NOT NULL | מפתח זר ל-Requests.Id |
| PreviousStatus | tinyint, NOT NULL | |
| NewStatus | tinyint, NOT NULL | |
| ChangedAt | datetime2, NOT NULL | UTC |
| ChangedBy | nvarchar(100), NOT NULL | |

## החלטות מרכזיות
- **Status ו-Priority נשמרים כ-tinyint** ומיוצגים ב-Enum בקוד. הם קטנים, מהירים לאינדוקס ולהשוואה, ומתאימים לסינון תכוף.
- **RowVersion כ-`rowversion`:** בסיס הנתונים הוא שמעדכן אותו בכל שינוי, ולכן אי אפשר לשכוח לעדכן אותו בקוד, והוא משמש לבקרת Concurrency בשרת ובבסיס הנתונים.
- **Id כ-int עם IDENTITY** ולא GUID: מפתח ראשי עולה ופשוט, בלי פיצול אינדקס, ומתאים לטווח של מאות אלפי רשומות. חלופה שנשקלה: GUID, שמתאים יותר להפצה בין מערכות, אך מגדיל את האינדקסים ואיטי יותר ללא `NEWSEQUENTIALID`.
- **תאריכים ב-UTC** באמצעות `datetime2`.
- **היסטוריה בטבלה נפרדת**, ללא מחיקה ועדכון של רשומות קיימות (Append-only).

## אינדקסים
כל אינדקס נמדד מול התרחיש שלו, עם Execution Plan לפני ואחרי, על 100,000 הפניות. התוצאות המלאות נמצאות ב-[performance/README.md](performance/README.md).

| אינדקס | עמודות | תרחיש שהוא תומך בו | logical reads לפני → אחרי |
|---|---|---|---|
| PK_Requests | Id | שליפה ועדכון לפי מזהה, ו-Key Lookup מהאינדקסים האחרים | – |
| IX_Requests_Status_CreatedAt | Status, CreatedAt DESC | ספירת הפניות לפי סטטוס, בכל בקשת רשימה מסוננת | 707 → 38 |
| IX_Requests_CreatedAt | CreatedAt | מיון ברירת המחדל (מהחדש לישן) וטווח תאריכים | 534 → 287, טווח: 534 → 74 |
| IX_Requests_OrganizationName | OrganizationName | סינון לפי ארגון, ורשימת שמות הארגונים להצעות בסינון | 3,682 → 669 |
| IX_Requests_AssignedTo_Status | AssignedTo, Status | סינון לפי מטפל, עם סטטוס או בלעדיו, ורשימת שמות המטפלים | 3,682 → 135 (מטפל וסטטוס) |
| PK_StatusHistory | Id | מפתח ראשי של טבלה שרק מוסיפים לה רשומות | – |
| IX_StatusHistory_RequestId_ChangedAt | RequestId, ChangedAt | ההיסטוריה של פנייה, מהחדש לישן | 1,459 → 15 |

כל אינדקס מוסיף עלות לכל כתיבה, ולכן אין אינדקסים מעבר לתרחישים שנמדדו. החיפוש הטקסטואלי (`LIKE '%...%'`) לא נעזר באינדקס רגיל. הוא צוואר הבקבוק של המערכת, והשיפור שלו מתועד ב-[performance/README.md](performance/README.md#bottleneck-ושיפור-החיפוש-הטקסטואלי).
