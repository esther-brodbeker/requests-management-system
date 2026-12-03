# B5 – תוכנית מימוש

**סטטוס:** הושלם

## שינויים
| קובץ | שינוי |
|---|---|
| `.editorconfig` (חדש, בתיקיית השורש) | `dotnet_diagnostic.CA2016.severity = error` |

**ללא חבילות חדשות.** הכלל CA2016 הוא חלק ממנתחי הקוד שמגיעים עם ה-.NET SDK. הקובץ בתיקיית השורש חל על כל הפרויקטים בפתרון, כולל הבדיקות.

שאר הקוד כבר מעביר את ה-Token בכל המקומות (ראו טבלת המצב הקיים ב-spec), ולכן אין צורך בשינוי קוד.

## זרימת ה-Token
```
לקוח מתנתק
  → HttpContext.RequestAborted          (ASP.NET Core)
  → CancellationToken ב-Action          (Model Binding אוטומטי)
  → IRequestQueryService                (פרמטר)
  → CountAsync / ToListAsync / ...      (EF Core)
  → SqlCommand.Cancel                   (SqlClient מבטל את השאילתה בשרת)
```

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **אכיפה ב-Build עם CA2016** | הכלל נבדק אוטומטית בכל Build, וקוד שלא מעביר Token לא נבנה. אין צורך לזכור לבדוק ידנית | בדיקה ידנית בכל Code Review: קל לפספס, במיוחד בקוד שנכתב בעזרת AI |
| **`.editorconfig` בתיקיית השורש** | מקום אחד שחל על כל הפרויקטים, והגדרה סטנדרטית שכל IDE מכיר | `<WarningsAsErrors>` בכל `.csproj`: חוזר על עצמו בחמישה קבצים |
| **Token כפרמטר ב-Action** | ASP.NET Core מחבר אותו ל-`RequestAborted` אוטומטית, והתלות בו גלויה בחתימת המתודה | `HttpContext.RequestAborted` בתוך השירות: מכניס תלות ב-HTTP לשכבת ה-Infrastructure |
| **אין `catch` ל-`OperationCanceledException`** | ASP.NET Core מזהה ביטול של בקשה שהלקוח עזב ואינו רושם אותו כשגיאה. `catch` היה מסתיר את הביטול ומחזיר תשובה שאיש לא יקבל | – |
