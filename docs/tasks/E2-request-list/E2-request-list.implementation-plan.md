# E2 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| קובץ | תוכן |
|---|---|
| `requests/request-list/request-list.ts` (חדש) | הרכיב: מצב המסננים, המיון והדף, וזרם הטעינה |
| `requests/request-list/request-list.html` (חדש) | טופס סינון, מצבי תצוגה, טבלה ודפדוף |
| `requests/request-list/request-list.css` (חדש) | עיצוב בסיסי |
| `requests/request-list/request-list.spec.ts` (חדש) | בדיקות יחידה |
| `requests/request-labels.ts` (חדש) | התוויות בעברית לערכי Enum, והמרת תאריכים מקומיים לטווח UTC |
| `app.routes.ts` | הנתיב הראשי מציג את הרשימה |
| `index.html` | `lang="he" dir="rtl"` וכותרת הדף בעברית |
| `app.ts`, `app.html`, `app.css`, `styles.css`, `app.spec.ts` | הכותרת "מערכת ניהול פניות", פריסה ועיצוב כלליים |

**ללא חבילות חדשות.**

## זרם הטעינה
```ts
// The query the list shows. Every user action emits a new query.
private readonly query$ = new BehaviorSubject<RequestQuery>(DEFAULT_QUERY);

protected readonly view = toSignal(
  this.query$.pipe(
    // switchMap unsubscribes from the previous request, so HttpClient cancels it
    // and a slow old response can never replace a newer one.
    switchMap((query) => this.load(query)),       // emits 'loading', then 'loaded' or 'failed'
    scan(reduce, { loading: true, result: null, error: null }),
  ),
  { requireSync: true },
);

private load(query: RequestQuery): Observable<ListEvent> {
  return this.api.getRequests(query).pipe(
    map((result) => ({ type: 'loaded', result })),
    // Inside switchMap: an error ends only this request, and the list keeps working.
    catchError((error) => of({ type: 'failed', error: toListError(error) })),
    startWith({ type: 'loading' }),
  );
}
```
- **`query$`** מחזיק את כל הפרמטרים. מיון, דפדוף, סינון ו-"נסה שוב" רק שולחים אליו שאילתה חדשה. `BehaviorSubject` נותן את השאילתה הנוכחית באופן סינכרוני, ולכן הפעולות מחושבות ממנה ישירות.
- **`switchMap`** מבטל את הבקשה הקודמת. ב-E3 החיפוש יתחבר לאותו זרם, עם `debounceTime` ו-`distinctUntilChanged`.
- **`scan`** בונה את מצב המסך מהאירועים: בזמן טעינה התוצאה הקודמת נשמרת ומוצגת מעומעמת, ובשגיאה היא מוסרת.
- **`toListError`** ממיר שגיאת HTTP להודעה: 0 ו-502–504 הם "אין חיבור לשרת", ל-400 מוצגות הודעות השדות (הודעה שחלה על כמה שדות, כמו טווח תאריכים, מוצגת פעם אחת), ולשאר מוצג `traceId`.

## טופס הסינון
Reactive Forms (`FormGroup` מ-`@angular/forms`, כבר בפרויקט). "סנן" ממיר את ערכי הטופס לפרמטרים: שדות ריקים נשמטים, ותאריכים מומרים לטווח UTC:
```ts
// "2026-01-31" in the user's time zone → start and end of that local day, as UTC instants.
export function startOfLocalDay(date: string): string  // new Date(y, m - 1, d).toISOString()
export function endOfLocalDay(date: string): string    // start of the next day minus 1 ms
```

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **מצב בזרם RxJS אחד עם `switchMap`** | ביטול בקשות קודמות מובנה, ומצב אחד ברור (Loading, Loaded, Error) | `subscribe` בכל פעולה: תשובה ישנה יכולה להגיע אחרי חדשה ולדרוס אותה |
| **Signal לפרמטרים, Observable לטעינה** | Signals לתצוגה (מומלץ ב-Angular החדש), RxJS לזרם הבקשות, שבו `switchMap` ו-`debounceTime` נדרשים (§7) | `rxResource` או `httpResource`: מסתירים את `switchMap` שהמבחן מבקש להראות |
| **הסינון נשלח ב-"סנן"** | בקשה אחת לכל שינוי מכוון, בלי עומס על השרת | שליחה בכל הקשה: בקשה לכל תו. ה-Debounce שמור לחיפוש (E3) |
| **התוצאה הקודמת מוצגת מעומעמת בזמן טעינה** | המסך לא קופץ בכל מעבר דף | ניקוי הטבלה בכל טעינה: הבהוב |
| **בדיקת הטווח בשרת בלבד** | מקור אמת אחד. ההודעה מה-ProblemDetails מוצגת | בדיקה כפולה בלקוח: שני מקומות לתחזק |
| **ממשק בעברית, קוד באנגלית** | הנתונים בעברית, וממשק משמאל לימין עם תוכן עברי נראה מעורב. `dir="rtl"` הופך גם את סדר העמודות והכפתורים | ממשק באנגלית: תוכן עברי בתוך פריסה משמאל לימין |
| **תבנית תאריך מפורשת** (`dd/MM/yyyy HH:mm`) | התבנית המקובלת בישראל, בלי לרשום נתוני Locale נוספים | `registerLocaleData` לעברית: קוד נוסף לתוצאה זהה בתבנית מספרית |
| **רכיב אחד לרשימה** | מסננים, טבלה ודפדוף משתפים מצב אחד. פיצול יוסיף העברת נתונים בלי תועלת בגודל הזה | רכיבי Filter, Table ו-Pager נפרדים |
