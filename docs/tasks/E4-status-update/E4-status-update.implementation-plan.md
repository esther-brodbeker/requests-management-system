# E4 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| קובץ | שינוי |
|---|---|
| `requests/status-editor/status-editor.ts`, `.html`, `.css` (חדש) | רכיב לשורה: בחירת הסטטוס, הכפתור, מצב "שומר…", קריאה ל-API ותרגום התשובה לתוצאה |
| `requests/status-editor/status-editor.spec.ts` (חדש) | בדיקות הרכיב |
| `requests/request-labels.ts` | `NEXT_STATUSES`: המעברים המותרים של C1, להצגת האפשרויות |
| `requests/request-list/request-list.ts`, `.html`, `.css` | שדה "שם המעדכן", עמודת "פעולה", הודעת התוצאה, והחלפת שורה ברשימה |
| `requests/request-list/request-list.spec.ts` | בדיקות לשילוב: החלפת השורה וההודעה |

**ללא חבילות חדשות.**

## הרכיב `StatusEditor`
```ts
@Component({ selector: 'app-status-editor', ... })
export class StatusEditor {
  readonly request = input.required<RequestDto>();
  readonly changedBy = input.required<string>();
  readonly finished = output<StatusUpdateResult>();   // success or failure, with a message

  protected readonly options = computed(() => NEXT_STATUSES[this.request().status]);
  protected readonly selected = linkedSignal(() => this.options()[0]);   // resets when the row is replaced
  protected readonly saving = signal(false);
  protected readonly canSave = computed(() => !this.saving() && this.changedBy().trim() !== '' && !!this.selected());

  protected save(): void {
    const status = this.selected();
    if (!this.canSave() || !status) return;        // a double click sends one request
    const request = this.request();
    this.saving.set(true);
    this.api.updateStatus(request.id, { status, rowVersion: request.rowVersion, changedBy: this.changedBy().trim() })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (updated) => this.finished.emit(updated result),
        error: (error) => this.finished.emit(toUpdateResult(request, status, error)),
      });
  }
}
```
`toUpdateResult` היא פונקציה נפרדת שממפה כל תשובת שגיאה להודעה, ולפנייה העדכנית כשיש (409). היא נבדקת ישירות, בלי HTTP.

## החלפת השורה ברשימה
הרשימה נבנית ב-`scan` (E2). עדכון מצליח או 409 נכנס לאותו `scan` כאירוע נוסף, שמחליף את השורה לפי מזהה:
```ts
private readonly replaced$ = new Subject<RequestDto>();

view = toSignal(
  merge(
    this.query$.pipe(switchMap((query) => this.load(query))),
    this.replaced$.pipe(map((request): ListEvent => ({ type: 'replaced', request }))),
  ).pipe(scan(reduce, initialView)),
);

case 'replaced':
  return { ...view, result: replaceItem(view.result, event.request) };
```
כך יש מקור אחד למצב המסך, והעדכון לא גורם לטעינה מחדש של הדף.

אחרי 409 השורה מודגשת למשך `HIGHLIGHT_MS` (3 שניות), כדי שהמשתמש יראה מה השתנה. הטיימר מתבטל כשהרכיב נהרס.

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **רכיב נפרד לשורה** | כל שורה מחזיקה מצב "שומר…" משלה, והקוד של העדכון והשגיאות שלו נשאר מחוץ לרשימה | הכול ברכיב הרשימה: מצב שמירה לכל שורה במפה, ורכיב ארוך |
| **החלפת השורה בתשובת השרת** | הסטטוס, `UpdatedAt` ו-`RowVersion` החדשים מגיעים מהשרת, ועדכון נוסף עובד מיד | טעינה מחדש של כל הדף: בקשה נוספת, והשורה עלולה להיעלם בגלל המסנן |
| **ב-409, השורה מקבלת את `currentRequest`** | המשתמש רואה את המצב האמיתי, והבחירה הבאה נשלחת עם ה-`RowVersion` הנכון | הודעה בלבד: עדכון חוזר היה מקבל 409 שוב, עד רענון |
| **ללא ניסיון חוזר אוטומטי ב-409** | משתמש אחר שינה את הפנייה, ורק המשתמש יכול להחליט אם השינוי שלו עדיין נכון | שליחה חוזרת עם ה-`RowVersion` החדש: דורסת את השינוי של המשתמש האחר, בדיוק מה ש-C2 מונע |
| **המעברים המותרים גם בלקוח** | מוצגות רק אפשרויות שיצליחו | כל הסטטוסים, ו-400 על רובם. השרת נשאר הבודק הקובע, וההודעה שלו מוצגת אם הרשימות לא תואמות |
| **`subscribe` ישיר לעדכון, בלי `switchMap`** | כל לחיצה היא פעולה נפרדת שחייבת להסתיים, ולחיצה כפולה חסומה ב-`saving` | `switchMap`: עדכון שני היה מבטל את הראשון בדפדפן, אבל לא בהכרח בשרת |
