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
3. אתחול Git ו-README ראשוני.
4. הגדרת `.gitignore` סטנדרטי של .NET (`dotnet new gitignore`), כך שתוצרי בנייה (`bin`, `obj`) וקבצי סביבה אינם נכנסים למאגר.

## החלטות
- **ארבע שכבות ולא פחות:** RULES.md §4 דורש הפרדה בין שכבות. Domain נשאר נקי מתלויות, ולכן אפשר לבדוק אותו בלי בסיס נתונים.
- **פרויקט בדיקות אחד:** בהיקף הזה פרויקט אחד מספיק. אפשר לפצל אם יידרש.
- **`.gitignore` מהתבנית הרשמית:** מכסה את כל תוצרי הבנייה והכלים של .NET ו-Visual Studio, במקום רשימה ידנית חלקית.
