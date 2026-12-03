# E1 – תוכנית מימוש

**סטטוס:** הושלם

## שלבים
1. יצירת הפרויקט מתיקיית השורש:
   ```
   npx @angular/cli@22.3.0 new client --routing --style=css --ssr=false --skip-git --defaults
   ```
   `--skip-git`: המאגר כבר קיים. `--ssr=false`: אפליקציה פנימית, אין צורך ב-Server Side Rendering.
2. מודלים, שירות, Proxy והגדרת `HttpClient`.
3. בדיקות יחידה לשירות.
4. `ng build`, `ng test`, ובדיקה ידנית של `ng serve` מול ה-API.

## קבצים
| קובץ | תוכן |
|---|---|
| `client/` (נוצר על ידי ה-CLI) | שלד הפרויקט |
| `client/proxy.conf.json` (חדש) | `/api` → `http://localhost:5026`, עם הסרת הקידומת `/api` |
| `client/angular.json` | `proxyConfig` לשרת הפיתוח |
| `client/src/app/app.config.ts` | `provideHttpClient(withFetch())` |
| `client/src/app/requests/request.models.ts` (חדש) | כל המודלים וטיפוסי הערכים |
| `client/src/app/requests/requests-api.service.ts` (חדש) | `RequestsApiService` |
| `client/src/app/requests/requests-api.service.spec.ts` (חדש) | בדיקות יחידה לשירות |
| `client/src/app/app.html`, `app.ts`, `index.html` | כותרת המערכת במקום דף הדוגמה של ה-CLI |
| `client/src/app/app.spec.ts` | בדיקת הכותרת מעודכנת לכותרת החדשה |

## מבנה התיקיות
התיקייה `requests/` מרכזת את כל מה ששייך לפניות: מודלים ושירות עכשיו, ורכיבי התצוגה ב-E2–E5. כך כל תחום עסקי במקום אחד.

## השירות
```ts
@Injectable({ providedIn: 'root' })
export class RequestsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/requests';

  getRequests(query: RequestQuery): Observable<PagedResult<RequestDto>> {
    return this.http.get<PagedResult<RequestDto>>(this.baseUrl, { params: toParams(query) });
  }
  getSummary(): Observable<RequestSummary> { ... }
  getHistory(id: number): Observable<StatusHistoryEntry[]> { ... }
  updateStatus(id: number, body: UpdateStatusRequest): Observable<RequestDto> { ... }
  bulkUpdateStatus(body: BulkUpdateStatusRequest): Observable<BulkUpdateStatusResponse> { ... }
}

// Empty values are left out, so the server applies its defaults.
function toParams(query: RequestQuery): HttpParams { ... }
```

## החלטות
| החלטה | נימוק | חלופה שנשקלה |
|---|---|---|
| **`npx` עם גרסה קבועה** | אין התקנה גלובלית, והגרסה מתועדת ושחזורית | התקנה גלובלית של `@angular/cli`: תלויה במחשב |
| **Proxy בפיתוח** | אין שינוי בשרת ואין CORS. אותה כתובת `/api` מתאימה ל-Reverse Proxy בייצור | CORS ב-API: קוד והגדרת מקורות מורשים בצד השרת |
| **שירות אחד לפניות** | חמש נקודות קצה של אותו משאב. קל למצוא ולבדוק | שירות לכל נקודת קצה: פיצול בלי תועלת |
| **השירות לא תופס שגיאות** | כל מסך מציג שגיאה אחרת (Error, 409). הטיפול שייך לרכיב | `catchError` בשירות: מסתיר את ה-409 מהמסך שצריך אותו |
| **Union של מחרוזות ל-Enums** | תואם לשמות שה-API שולח, ובודק בזמן קומפילציה | `enum` של TypeScript: קוד נוסף בזמן ריצה בלי תועלת |
| **`withFetch()`** | ההמלצה של Angular ל-`HttpClient` בגרסאות החדשות | `XMLHttpRequest` (ברירת המחדל הישנה) |
| **בלי ספריית UI** | לא נדרשת למבחן. HTML ו-CSS פשוטים מספיקים | Angular Material: חבילה נוספת |

## גרסאות
Angular 22.3, TypeScript 6.0, RxJS 7.8, Vitest 5.1, Node 26.14, npm 11.21. ה-CLI לא הציג אזהרה על גרסת Node.
