# A1 – תוכנית מימוש

**סטטוס:** הושלם

## מבנה
```
RequestsManagement.sln
src/
  Api/             ASP.NET Core Web API (Controllers, OpenAPI)
  Application/     לוגיקה עסקית וממשקים
  Domain/          Entities ו-Enums, ללא תלויות
  Infrastructure/  EF Core ומימושים חיצוניים
tests/
  Api.Tests/       xUnit
```

## שלבים שבוצעו
1. יצירת Solution וחמשת הפרויקטים ב-.NET 10 (`net10.0`, Nullable ו-ImplicitUsings פעילים).
2. הוספת הפניות בין הפרויקטים לפי כיוון התלויות.
3. אתחול Git, README ראשוני וקומיט `7bf4c8b`.

## החלטות
- **ארבע שכבות ולא פחות:** RULES.md §4 דורש הפרדה בין שכבות. Domain נשאר נקי מתלויות, ולכן אפשר לבדוק אותו בלי בסיס נתונים.
- **פרויקט בדיקות אחד:** בהיקף הזה פרויקט אחד מספיק. אפשר לפצל אם יידרש.

## ממצא בבקרה ותיקונו
- בקומיט `7bf4c8b` נכנסו כ-250 קבצים מתיקיות `bin` ו-`obj`, כי לא היה `.gitignore`.
- תיקון: נוסף `.gitignore` (`dotnet new gitignore`), והתיקיות מוסרות מהמעקב ב-`git rm -r --cached`. התיקון נכנס בקומיט נפרד עם מזהה A1.
