# A1 – הקמת Solution ומאגר Git, מבנה שכבות

**סטטוס:** הושלם
**סעיף במבדק:** §10 | **תלות:** – | **מאמץ משוער:** 1.5 שעות

## מטרה
להקים את שלד הפתרון: Solution עם הפרדה לשכבות, פרויקט בדיקות ומאגר Git, כבסיס לכל המשימות הבאות.

## דרישות
- Solution אחד עם ארבע שכבות: Api, Application, Domain, Infrastructure.
- כיוון התלויות: Api → Application, Infrastructure; Infrastructure → Application, Domain; Application → Domain. Domain לא תלוי באף שכבה.
- פרויקט בדיקות xUnit תחת `tests/`.
- מאגר Git עם README ראשוני.
- `bin` ו-`obj` לא נכנסים למאגר (RULES.md §3).

## לא נכלל
- קוד עסקי, בסיס נתונים, Endpoints.

## קריטריוני קבלה
- `dotnet build` עובר ללא שגיאות.
- הפניות בין הפרויקטים תואמות את כיוון התלויות.
- המאגר אינו מכיל קבצי בנייה.
