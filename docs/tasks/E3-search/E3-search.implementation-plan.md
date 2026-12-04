# E3 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| קובץ | שינוי |
|---|---|
| `requests/request-list/request-list.ts` | `FormControl` לחיפוש, וזרם ה-Debounce שמעדכן את השאילתה |
| `requests/request-list/request-list.html` | שדה החיפוש, כפתור הניקוי והודעת Empty לחיפוש |
| `requests/request-list/request-list.css` | עיצוב השדה |
| `requests/request-list/request-list.spec.ts` | בדיקות לחיפוש, עם שעון מדומה של Vitest |

**ללא חבילות חדשות.** `debounceTime` ו-`distinctUntilChanged` הם חלק מ-RxJS.

## הזרם
```ts
export const SEARCH_DEBOUNCE_MS = 300;

protected readonly search = new FormControl('', { nonNullable: true });

constructor() {
  this.search.valueChanges
    .pipe(
      map((text) => text.trim()),
      debounceTime(SEARCH_DEBOUNCE_MS),           // 300ms after the last key press
      distinctUntilChanged(),                     // "abc" and "abc " are the same search
      // The query may already hold this text, after "Clear" or after an immediate clear.
      filter((text) => text !== (this.query$.value.search ?? '')),
      takeUntilDestroyed(),
    )
    .subscribe((text) => this.update({ search: text || null, page: 1 }));
}
```
"נקה" מעביר את ניקוי החיפוש יחד עם המסננים (`applyFilters({ search: null })`), כך שנשלחת בקשה אחת. כפתור ✕ מעדכן את השאילתה מיד.

החיפוש לא שולח בקשות בעצמו. הוא רק מעדכן את `query$`, וממנו ממשיך הזרם של E2: `switchMap` לבקשה, ו-`scan` למצב המסך. כך יש מקום אחד שמבטל בקשות ומנהל את Loading, Empty ו-Error, לחיפוש ולכל שאר הפעולות.

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **החיפוש מעדכן את `query$` של E2** | בקשה אחת בכל רגע, וביטול אחד לכל סוגי הפעולות. סינון בזמן שחיפוש רץ מבטל את החיפוש, ולהפך | זרם נפרד לחיפוש עם `switchMap` משלו: שני זרמים שעלולים להחזיר תשובות בסדר הפוך |
| **`trim` לפני `distinctUntilChanged`** | רווח בסוף לא משנה את התוצאה בשרת (B3), ולכן לא שולח בקשה | השוואה של הטקסט הגולמי: בקשה מיותרת על כל רווח |
| **`filter` מול השאילתה הנוכחית** | "נקה" מאפס את השדה ואת השאילתה יחד. ה-`filter` מונע בקשה שנייה כשה-Debounce של השדה מגיע אחר כך | ניקוי השדה בלי אירוע (`emitEvent: false`): `distinctUntilChanged` זוכר את הטקסט הישן, וחיפוש חוזר של אותו טקסט לא היה נשלח |
| **כפתור ✕ מנקה מיד** | פעולה מכוונת, אין סיבה לחכות 300ms | ניקוי דרך ה-Debounce |
| **`takeUntilDestroyed`** | המנוי נסגר כשהרכיב נהרס | `Subscription` ידני ו-`ngOnDestroy` |

## בדיקות
`vi.useFakeTimers()` מאפשר לקדם את הזמן בבדיקה (`vi.advanceTimersByTime(300)`) בלי להמתין באמת, וכך לבדוק את ה-Debounce בדיוק.
