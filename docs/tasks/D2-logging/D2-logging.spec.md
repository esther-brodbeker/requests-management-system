# D2 – Logging בנקודות משמעותיות, ללא מידע רגיש

**סטטוס:** הושלם
**סעיף במבדק:** §10 | **תלות:** D1 | **מאמץ משוער:** 1 שעה

## מטרה
הלוג של השרת מספר מה קרה במערכת: אילו בקשות הגיעו וכמה זמן לקחו, אילו סטטוסים השתנו, ומתי עדכון נדחה או התנגש בעדכון אחר. הלוג מובנה (שדות עם שם ולא טקסט חופשי), ואין בו מידע אישי או סודות.

## המצב לפני המשימה
| מה נרשם | הבעיה |
|---|---|
| חריגה לא צפויה, עם `TraceId` (D1) | תקין |
| Seeding: התחלה, דילוג וסיום עם זמן | תקין |
| כל פקודת SQL של EF Core, ברמת Information, בכל סביבה | בסביבת Production זה רעש רב בכל בקשה |
| בקשות HTTP: לא נרשמות | אין תיעוד של מה הגיע, איזה קוד חזר וכמה זמן לקח |
| שינוי סטטוס, Conflict, מעבר לא מותר, Bulk: לא נרשמים | הפעולות החשובות במערכת לא משאירות עקבות בלוג |

## ההתנהגות אחרי השינוי
| נקודה | רמה | תוכן (שדות) |
|---|---|---|
| כל בקשת HTTP | Information | `Method`, `Path`, `StatusCode`, `Duration`, בשורה אחת |
| שינוי סטטוס של פנייה | Information | `RequestId`, `OldStatus`, `NewStatus` |
| עדכון שנדחה (לא נמצא, Conflict, מעבר לא מותר) | Information | `RequestId`, `Outcome`, `NewStatus` |
| עדכון שהפסיד במרוץ בזמן השמירה | Warning | `RequestId` |
| Bulk: סיכום | Information | `NewStatus`, `Total`, `Succeeded`, `Failed`, `ElapsedMs` |
| Bulk: פניות שהפסידו במרוץ והוצאו מהשמירה | Warning | `LostRaceCount` |
| פקודות SQL | Information ב-Development, Warning ב-Production | ללא שינוי בתוכן. ערכי הפרמטרים לא מוצגים |

כל שורה בתוך בקשה כוללת את ה-`TraceId` (מ-D1), ולכן אפשר לקשר את כל השורות של אותה בקשה.

דוגמה:
```
info: Infrastructure.Requests.RequestCommandService[0]
      => SpanId:a6fdb86403380e8b, TraceId:e98a4eadb3a2e6deccbb41003b3bc9a4, ... => RequestPath:/requests/13/status ...
      Request 13 status changed from InProgress to Completed
```

## מה לא נרשם
- שם המשנה (`changedBy`), כותרת הפנייה, שם הארגון ושם המטפל: מידע אישי או עסקי.
- `rowVersion`, מחרוזת החיבור, כותרות HTTP (כולל `Authorization` ו-`Cookie`) וגוף הבקשה והתשובה.
- ה-Query String: הוא כולל את טקסט החיפוש, שעשוי להכיל שמות.
- ערכי הפרמטרים של פקודות SQL: `EnableSensitiveDataLogging` נשאר כבוי.

## לא נכלל
- שליחת הלוג למערכת חיצונית (Seq, Application Insights) או לקובץ: דורש חבילות ותשתית.
- לוג לשאילתות הקריאה (רשימה, סיכום, היסטוריה): הבקשה עצמה נרשמת עם הזמן שלה, וזה מספיק לזיהוי בקשה איטית.

## קריטריוני קבלה
- כל הנקודות בטבלה נרשמות ברמה ובשדות שצוינו, עם הודעות תבנית (לא שרשור מחרוזות).
- אין בלוג `changedBy`, כותרות, `rowVersion`, Query String או מחרוזת חיבור.
- ב-Production פקודות SQL לא נרשמות. ב-Development הן נרשמות.
- תשובות ה-API לא משתנות.
- ללא חבילות חדשות.
- `dotnet build` ו-`dotnet test` עוברים.
