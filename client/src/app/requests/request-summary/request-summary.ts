import { DecimalPipe } from '@angular/common';
import { Component, inject, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Observable, Subject, catchError, map, merge, of, scan, startWith, switchMap } from 'rxjs';
import { LoadError, toLoadError } from '../http-errors';
import { PRIORITY_LABELS, STATUS_LABELS } from '../request-labels';
import { RequestSummary as Summary } from '../request.models';
import { RequestsApiService } from '../requests-api.service';

// The last summary stays on screen while a new one loads, so the numbers do not flash.
interface SummaryView {
  loading: boolean;
  summary: Summary | null;
  error: LoadError | null;
}

type SummaryEvent =
  | { type: 'loading' }
  | { type: 'loaded'; summary: Summary }
  | { type: 'failed'; error: LoadError };

// The number of requests by status and by priority, for the whole system (GET /requests/summary).
@Component({
  selector: 'app-request-summary',
  imports: [DecimalPipe],
  templateUrl: './request-summary.html',
  styleUrl: './request-summary.css',
})
export class RequestSummary {
  private readonly api = inject(RequestsApiService);

  // The list increases this after a status update, so the summary loads again.
  readonly refresh = input(0);

  protected readonly statusLabels = STATUS_LABELS;
  protected readonly priorityLabels = PRIORITY_LABELS;

  private readonly reload$ = new Subject<void>();

  protected readonly view = toSignal(
    merge(toObservable(this.refresh), this.reload$).pipe(
      // A new load cancels the one still running, so an old response never replaces a newer one.
      switchMap(() => this.load()),
      scan(reduce, { loading: true, summary: null, error: null } as SummaryView),
    ),
    { initialValue: { loading: true, summary: null, error: null } as SummaryView },
  );

  protected reload(): void {
    this.reload$.next();
  }

  protected percent(count: number, total: number): number {
    return total ? (count * 100) / total : 0;
  }

  private load(): Observable<SummaryEvent> {
    return this.api.getSummary().pipe(
      map((summary): SummaryEvent => ({ type: 'loaded', summary })),
      catchError((error: unknown) =>
        of<SummaryEvent>({ type: 'failed', error: toLoadError(error, 'לא ניתן לטעון את הסיכום') }),
      ),
      startWith<SummaryEvent>({ type: 'loading' }),
    );
  }
}

function reduce(view: SummaryView, event: SummaryEvent): SummaryView {
  switch (event.type) {
    case 'loading':
      return { ...view, loading: true, error: null };
    case 'loaded':
      return { loading: false, summary: event.summary, error: null };
    case 'failed':
      return { loading: false, summary: null, error: event.error };
  }
}
