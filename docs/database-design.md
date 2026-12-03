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

## אינדקסים התחלתיים (יאומתו במדידה בשלב הביצועים)
| אינדקס | עמודות | תרחיש שהוא תומך בו |
|---|---|---|
| PK_Requests | Id | שליפה ועדכון לפי מזהה |
| IX_Requests_Status_CreatedAt | Status, CreatedAt DESC | סינון לפי סטטוס עם מיון לפי תאריך |
| IX_Requests_AssignedTo_Status | AssignedTo, Status | רשימת הפניות של מטפל לפי סטטוס |
| IX_Requests_OrganizationName | OrganizationName | סינון ותחילת חיפוש לפי שם ארגון |
| IX_Requests_CreatedAt | CreatedAt | סינון וטווחי תאריכים |
| IX_StatusHistory_RequestId_ChangedAt | RequestId, ChangedAt | צפייה בהיסטוריה של פנייה |

כל אינדקס מוסיף עלות לכתיבה ולכן לא נוספו אינדקסים מעבר לתרחישים המרכזיים. הכרעה סופית נעשית לפי Execution Plan לפני ואחרי (משימה F3).
