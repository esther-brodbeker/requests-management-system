# E5 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| קובץ | שינוי |
|---|---|
| `requests/request-summary/request-summary.ts`, `.html`, `.css`, `.spec.ts` (חדש) | רכיב הסיכום |
| `requests/status-history/status-history.ts`, `.html`, `.css`, `.spec.ts` (חדש) | רכיב ההיסטוריה של פנייה אחת |
| `requests/request-list/request-list.ts`, `.html`, `.css`, `.spec.ts` | הצבת הסיכום, כפתור "היסטוריה" ושורת ההיסטוריה, וטעינה מחדש אחרי עדכון |
| `requests/http-errors.ts` (חדש) | `toLoadError`: תרגום שגיאת HTTP להודעה, משותף לרשימה, לסיכום ולהיסטוריה. מחליף את `toListError` של הרשימה |
| `styles.css` | תגיות הסטטוס (`.badge`) עוברות לעיצוב הכללי, כדי שהסיכום ישתמש באותם צבעים |

**ללא חבילות חדשות.**

## טעינה לפי קלט, באותו דפוס של הרשימה
כל רכיב מקבל קלט, ממיר אותו ל-Observable (`toObservable`) וטוען עם `switchMap`. שינוי בקלט מבטל את הבקשה הקודמת, וכך תשובה ישנה לא דורסת חדשה. המצב נבנה ב-`scan`, כמו ברשימה (E2).

```ts
// RequestSummary: reloads when the list says the data changed
readonly refresh = input(0);
private readonly reload$ = new Subject<void>();      // "רענן" and "נסה שוב"
view = toSignal(
  merge(toObservable(this.refresh), this.reload$).pipe(
    switchMap(() => this.api.getSummary().pipe(map(loaded), catchError(failed), startWith(loading))),
    scan(reduce, initialView)),
  { initialValue: loadingView });   // toObservable emits on the first change detection

// StatusHistory: reloads when the request is replaced after an update (new rowVersion)
readonly request = input.required<RequestDto>();
private readonly key = computed(() => `${this.request().id}:${this.request().rowVersion}`);
```

## שילוב ברשימה
- `summaryVersion = signal(0)`: עולה ב-1 אחרי עדכון מוצלח או 409, ומועבר ל-`<app-request-summary [refresh]>`.
- `openHistoryId = signal<number | null>(null)`: "היסטוריה" פותח או סוגר. כל שינוי בשאילתה (`update`) סוגר.
- שורת ההיסטוריה נוספת בתוך ה-`@for`, מתחת לשורה שלה, עם `colspan` לכל רוחב הטבלה. הכפתור מסמן `aria-expanded` ו-`aria-controls`.
- ההיסטוריה מקבלת את אותו אובייקט פנייה שבשורה. כשהשורה מוחלפת אחרי עדכון (E4), ה-`rowVersion` משתנה וההיסטוריה נטענת מחדש, בלי קוד נוסף ברשימה.

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **סיכום ברשימה, באותו מסך** | המשתמש רואה את התמונה הכללית ואת הפניות יחד, והסיכום מתעדכן מיד אחרי עדכון | דף סיכום נפרד: עוד ניווט, והעדכון לא נראה |
| **טעינה מחדש של הסיכום אחרי עדכון** | השרת מבטל את ה-Cache בעדכון (D3), ולכן בקשה אחת מחזירה מספרים נכונים | חישוב מקומי (+1/−1): משכפל לוגיקה של השרת, ושגוי כשמשתמשים אחרים מעדכנים |
| **היסטוריה בשורה נפתחת** | נשארים באותו הקשר ובאותו עמוד. נטענת רק כשמבקשים | חלון (Dialog): מסתיר את הרשימה. דף נפרד: מאבד את מצב הרשימה |
| **מפתח טעינה: מזהה ו-`rowVersion`** | כל שינוי בפנייה משנה את ה-`rowVersion`, ולכן ההיסטוריה נטענת מחדש בדיוק כשצריך | אירוע נפרד מהרשימה להיסטוריה: עוד חיבור שצריך לזכור |
| **מספרים ואחוזים, בלי גרף** | שבעה ערכים נקראים בבירור, ובלי חבילה נוספת | ספריית גרפים: חבילה חדשה לתועלת קטנה |
| **`toListError` משותף** | אותן הודעות לאותן שגיאות בכל המסך | עותק בכל רכיב |
