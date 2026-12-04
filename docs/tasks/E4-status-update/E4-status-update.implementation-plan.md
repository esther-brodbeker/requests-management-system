# E4 – תוכנית מימוש

**סטטוס:** הושלם

## קבצים
| קובץ | שינוי |
|---|---|
| `requests/status-editor/status-editor.ts`, `.html`, `.css` (חדש) | רכיב לשורה: בחירת הסטטוס, הכפתור ומצב "שומר…" |
| `requests/status-update.ts`, `.spec.ts` (חדש) | תרגום תשובת העדכון להודעה ולפנייה העדכנית |
| `requests/status-editor/status-editor.spec.ts` (חדש) | בדיקות הרכיב |
| `requests/request-labels.ts` | `NEXT_STATUSES`: המעברים המותרים של C1, להצגת האפשרויות |
| `requests/request-list/request-list.ts`, `.html`, `.css` | שדה "שם המעדכן", עמודת "פעולה", שליחת העדכון, הודעת התוצאה, והחלפת שורה ברשימה |
| `requests/request-list/request-list.spec.ts` | בדיקות לשילוב: החלפת השורה וההודעה |

**ללא חבילות חדשות.**

## הרכיב `StatusEditor` ושליחת העדכון
הרכיב של השורה מציג בלבד: את הסטטוסים המותרים, את הכפתור ואת מצב "שומר…". את העדכון שולחת הרשימה, כי היא נשארת על המסך גם כשהשורה יוצאת ממנו (מעבר עמוד, סינון או חיפוש לפני שהשרת ענה). כך התוצאה תמיד מוצגת והסיכום תמיד מתעדכן.

```ts
export class StatusEditor {
  readonly request = input.required<RequestDto>();
  readonly changedBy = input.required<string>();
  readonly saving = input(false);
  readonly save = output<RequestStatus>();          // the chosen status

  protected readonly options = computed(() => NEXT_STATUSES[this.request().status]);
  protected readonly selected = linkedSignal(() => this.options()[0]);   // resets when the row is replaced
  protected readonly canSave = computed(() => !this.saving() && this.changedBy().trim() !== '' && !!this.selected());
}

// RequestList
protected readonly savingIds = signal<ReadonlySet<number>>(new Set());

protected updateStatus(request: RequestDto, status: RequestStatus): void {
  if (this.savingIds().has(request.id)) return;      // a double click sends one request
  this.setSaving(request.id, true);
  this.api.updateStatus(request.id, { status, rowVersion: request.rowVersion, changedBy: this.changedBy().trim() })
    .pipe(finalize(() => this.setSaving(request.id, false)))
    .subscribe({
      next: (updated) => this.statusUpdated(toUpdatedResult(updated)),
      error: (error) => this.statusUpdated(toUpdateResult(request, status, error)),
    });
}
```
`toUpdatedResult` ו-`toUpdateResult` (בקובץ `requests/status-update.ts`) הן פונקציות נפרדות שממפות כל תשובה להודעה, ולפנייה העדכנית כשיש (409). הן נבדקות ישירות, בלי HTTP, ומשתמשות בפונקציות המשותפות לזיהוי שגיאות (`http-errors.ts`).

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
| **רכיב תצוגה לשורה, והעדכון נשלח מהרשימה** | השורה עלולה לצאת מהמסך לפני שהשרת עונה. הרשימה נשארת, ולכן ההודעה מוצגת והסיכום מתעדכן תמיד. תרגום התשובות נמצא בפונקציות נפרדות, כך שהרשימה לא מתארכת | הקריאה לשרת מתוך רכיב השורה: כשהשורה יוצאת מהמסך התוצאה אובדת, אף שהעדכון נשמר |
| **החלפת השורה בתשובת השרת** | הסטטוס, `UpdatedAt` ו-`RowVersion` החדשים מגיעים מהשרת, ועדכון נוסף עובד מיד | טעינה מחדש של כל הדף: בקשה נוספת, והשורה עלולה להיעלם בגלל המסנן |
| **ב-409, השורה מקבלת את `currentRequest`** | המשתמש רואה את המצב האמיתי, והבחירה הבאה נשלחת עם ה-`RowVersion` הנכון | הודעה בלבד: עדכון חוזר היה מקבל 409 שוב, עד רענון |
| **ללא ניסיון חוזר אוטומטי ב-409** | משתמש אחר שינה את הפנייה, ורק המשתמש יכול להחליט אם השינוי שלו עדיין נכון | שליחה חוזרת עם ה-`RowVersion` החדש: דורסת את השינוי של המשתמש האחר, בדיוק מה ש-C2 מונע |
| **המעברים המותרים גם בלקוח** | מוצגות רק אפשרויות שיצליחו | כל הסטטוסים, ו-400 על רובם. השרת נשאר הבודק הקובע, וההודעה שלו מוצגת אם הרשימות לא תואמות |
| **`subscribe` ישיר לעדכון, בלי `switchMap`** | כל לחיצה היא פעולה נפרדת שחייבת להסתיים, גם אם המשתמש עבר עמוד. לחיצה כפולה חסומה ב-`savingIds` | `switchMap`: עדכון שני היה מבטל את הראשון בדפדפן, אבל לא בהכרח בשרת |
