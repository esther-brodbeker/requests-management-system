import { DatePipe } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Observable, Subject, catchError, map, merge, of, scan, startWith, switchMap } from 'rxjs';
import { LoadError, toLoadError } from '../http-errors';
import { STATUS_LABELS } from '../request-labels';
import { RequestDto, StatusHistoryEntry } from '../request.models';
import { RequestsApiService } from '../requests-api.service';

interface HistoryView {
  loading: boolean;
  entries: StatusHistoryEntry[] | null;
  error: LoadError | null;
}

type HistoryEvent =
  | { type: 'loading' }
  | { type: 'loaded'; entries: StatusHistoryEntry[] }
  | { type: 'failed'; error: LoadError };

// The status changes of one request, oldest first (GET /requests/{id}/history).
@Component({
  selector: 'app-status-history',
  imports: [DatePipe],
  templateUrl: './status-history.html',
  styleUrl: './status-history.css',
})
export class StatusHistory {
  private readonly api = inject(RequestsApiService);

  readonly request = input.required<RequestDto>();

  protected readonly statusLabels = STATUS_LABELS;

  // Every change to a request gives it a new rowVersion. When the list replaces the row after an update,
  // the key changes and the history loads again, with the new change in it.
  private readonly key = computed(() => `${this.request().id}:${this.request().rowVersion}`);
  private readonly retry$ = new Subject<void>();

  protected readonly view = toSignal(
    merge(toObservable(this.key), this.retry$).pipe(
      switchMap(() => this.load(this.request().id)),
      scan(reduce, { loading: true, entries: null, error: null } as HistoryView),
    ),
    { initialValue: { loading: true, entries: null, error: null } as HistoryView },
  );

  protected retry(): void {
    this.retry$.next();
  }

  private load(id: number): Observable<HistoryEvent> {
    return this.api.getHistory(id).pipe(
      map((entries): HistoryEvent => ({ type: 'loaded', entries })),
      catchError((error: unknown) =>
        of<HistoryEvent>({
          type: 'failed',
          error: toLoadError(error, 'לא ניתן לטעון את ההיסטוריה', 'הפנייה לא נמצאה'),
        }),
      ),
      startWith<HistoryEvent>({ type: 'loading' }),
    );
  }
}

function reduce(view: HistoryView, event: HistoryEvent): HistoryView {
  switch (event.type) {
    case 'loading':
      return { ...view, loading: true, error: null };
    case 'loaded':
      return { loading: false, entries: event.entries, error: null };
    case 'failed':
      return { loading: false, entries: null, error: event.error };
  }
}
