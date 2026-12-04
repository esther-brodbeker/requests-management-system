import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, FormControl, ReactiveFormsModule } from '@angular/forms';
import {
  BehaviorSubject,
  Observable,
  catchError,
  debounceTime,
  distinctUntilChanged,
  filter,
  map,
  of,
  scan,
  startWith,
  switchMap,
} from 'rxjs';
import { PRIORITY_LABELS, STATUS_LABELS, endOfLocalDay, startOfLocalDay } from '../request-labels';
import {
  PagedResult,
  ProblemDetails,
  REQUEST_PRIORITIES,
  REQUEST_STATUSES,
  RequestDto,
  RequestQuery,
  RequestSortField,
  SortDirection,
} from '../request.models';
import { RequestsApiService } from '../requests-api.service';

export interface ListError {
  title: string;
  details: string[];
  traceId?: string;
}

// What the list shows. The last result stays while the next page loads, so the screen does not jump.
interface ListView {
  loading: boolean;
  result: PagedResult<RequestDto> | null;
  error: ListError | null;
}

type ListEvent =
  | { type: 'loading' }
  | { type: 'loaded'; result: PagedResult<RequestDto> }
  | { type: 'failed'; error: ListError };

// The same defaults as the API: first page, 20 requests, newest first.
const DEFAULT_QUERY: RequestQuery = { page: 1, pageSize: 20, sortBy: 'CreatedAt', sortDirection: 'Desc' };

// A search request is sent this long after the last key press, not on every character.
export const SEARCH_DEBOUNCE_MS = 300;

// The first direction when sorting by a new field: newest and most urgent first, titles A to Z.
const FIRST_DIRECTION: Record<RequestSortField, SortDirection> = {
  CreatedAt: 'Desc',
  Priority: 'Desc',
  Title: 'Asc',
};

@Component({
  selector: 'app-request-list',
  imports: [ReactiveFormsModule, DatePipe, DecimalPipe],
  templateUrl: './request-list.html',
  styleUrl: './request-list.css',
})
export class RequestList {
  private readonly api = inject(RequestsApiService);

  protected readonly statuses = REQUEST_STATUSES;
  protected readonly priorities = REQUEST_PRIORITIES;
  protected readonly statusLabels = STATUS_LABELS;
  protected readonly priorityLabels = PRIORITY_LABELS;
  protected readonly pageSizes = [10, 20, 50, 100];

  // Applied only on submit, so typing in a text field does not send a request per character.
  protected readonly filters = inject(FormBuilder).nonNullable.group({
    status: '',
    priority: '',
    organizationName: '',
    assignedTo: '',
    createdFrom: '',
    createdTo: '',
  });

  // Free-text search in the title or the organization name. Sent while typing, after a pause.
  protected readonly search = new FormControl('', { nonNullable: true });

  // The query the list shows. Every user action emits a new query.
  private readonly query$ = new BehaviorSubject<RequestQuery>(DEFAULT_QUERY);
  protected readonly query = toSignal(this.query$, { requireSync: true });

  protected readonly view = toSignal(
    this.query$.pipe(
      // switchMap unsubscribes from the previous request, so HttpClient cancels it
      // and a slow old response can never replace a newer one.
      switchMap((query) => this.load(query)),
      scan(reduce, { loading: true, result: null, error: null } as ListView),
    ),
    { requireSync: true },
  );

  constructor() {
    // The search only updates the query. Loading, cancelling and the screen states are handled by the
    // same stream as every other action, so a search and a filter change can never race each other.
    this.search.valueChanges
      .pipe(
        map((text) => text.trim()),
        debounceTime(SEARCH_DEBOUNCE_MS),
        // Only spaces added or removed: the same search on the server, so no request.
        distinctUntilChanged(),
        // The query may already hold this text: "Clear" and the clear button update it at once.
        filter((text) => text !== (this.query$.value.search ?? '')),
        takeUntilDestroyed(),
      )
      .subscribe((text) => this.update({ search: text || null, page: 1 }));
  }

  protected sortBy(field: RequestSortField): void {
    const current = this.query$.value;
    const sortDirection =
      current.sortBy === field ? (current.sortDirection === 'Asc' ? 'Desc' : 'Asc') : FIRST_DIRECTION[field];
    this.update({ sortBy: field, sortDirection, page: 1 });
  }

  protected ariaSort(field: RequestSortField): 'ascending' | 'descending' | 'none' {
    const query = this.query();
    if (query.sortBy !== field) {
      return 'none';
    }
    return query.sortDirection === 'Asc' ? 'ascending' : 'descending';
  }

  protected goToPage(page: number): void {
    this.update({ page });
  }

  protected changePageSize(pageSize: string): void {
    this.update({ pageSize: Number(pageSize), page: 1 });
  }

  protected applyFilters(changes: Partial<RequestQuery> = {}): void {
    const value = this.filters.getRawValue();
    this.update({
      ...changes,
      page: 1,
      status: (value.status || null) as RequestQuery['status'],
      priority: (value.priority || null) as RequestQuery['priority'],
      organizationName: value.organizationName.trim() || null,
      assignedTo: value.assignedTo.trim() || null,
      createdFrom: value.createdFrom ? startOfLocalDay(value.createdFrom) : null,
      createdTo: value.createdTo ? endOfLocalDay(value.createdTo) : null,
    });
  }

  // Clears the filters and the search together, in one request.
  protected clearFilters(): void {
    this.filters.reset();
    this.search.setValue('');
    this.applyFilters({ search: null });
  }

  // A deliberate action, so the list updates at once, without the debounce.
  protected clearSearch(): void {
    this.search.setValue('');
    this.update({ search: null, page: 1 });
  }

  // Sends the same query again.
  protected retry(): void {
    this.update({});
  }

  private update(changes: Partial<RequestQuery>): void {
    this.query$.next({ ...this.query$.value, ...changes });
  }

  private load(query: RequestQuery): Observable<ListEvent> {
    return this.api.getRequests(query).pipe(
      map((result): ListEvent => ({ type: 'loaded', result })),
      // Inside switchMap: an error ends only this request, and the list keeps working.
      catchError((error: unknown) => of<ListEvent>({ type: 'failed', error: toListError(error) })),
      startWith<ListEvent>({ type: 'loading' }),
    );
  }
}

function reduce(view: ListView, event: ListEvent): ListView {
  switch (event.type) {
    case 'loading':
      return { ...view, loading: true, error: null };
    case 'loaded':
      return { loading: false, result: event.result, error: null };
    case 'failed':
      return { loading: false, result: null, error: event.error };
  }
}

// Turns an HTTP error into a message for the user. 400 shows the server's field messages.
export function toListError(error: unknown): ListError {
  if (!(error instanceof HttpErrorResponse)) {
    return { title: 'אירעה שגיאה בטעינת הפניות', details: [] };
  }

  // 0: the browser got no response. 502–504: the dev server proxy could not reach the API.
  if (error.status === 0 || error.status === 502 || error.status === 503 || error.status === 504) {
    return { title: 'אין חיבור לשרת', details: [] };
  }

  const problem = (typeof error.error === 'object' ? error.error : null) as ProblemDetails | null;
  if (error.status === 400) {
    // A message that applies to several fields (such as an invalid date range) is shown once.
    const details = problem?.errors ? Object.values(problem.errors).flat() : [problem?.detail ?? ''];
    return { title: 'הבקשה לא תקינה:', details: [...new Set(details)].filter(Boolean) };
  }

  return { title: 'אירעה שגיאה בטעינת הפניות', details: [], traceId: problem?.traceId };
}
