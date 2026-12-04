import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, FormControl, ReactiveFormsModule, ValidationErrors } from '@angular/forms';
import {
  BehaviorSubject,
  Observable,
  catchError,
  debounceTime,
  distinctUntilChanged,
  filter,
  finalize,
  map,
  merge,
  of,
  scan,
  startWith,
  Subject,
  switchMap,
} from 'rxjs';
import { PRIORITY_LABELS, STATUS_LABELS, endOfLocalDay, startOfLocalDay } from '../request-labels';
import {
  PagedResult,
  REQUEST_PRIORITIES,
  REQUEST_STATUSES,
  RequestDto,
  RequestQuery,
  RequestSortField,
  RequestStatus,
  SortDirection,
} from '../request.models';
import { LoadError, toLoadError } from '../http-errors';
import { RequestsApiService } from '../requests-api.service';
import { RequestSummary } from '../request-summary/request-summary';
import { NamePicker } from '../name-picker/name-picker';
import { StatusEditor } from '../status-editor/status-editor';
import { StatusHistory } from '../status-history/status-history';
import { StatusUpdateResult, toUpdateResult, toUpdatedResult } from '../status-update';

// What the list shows. The last result stays while the next page loads, so the screen does not jump.
interface ListView {
  loading: boolean;
  result: PagedResult<RequestDto> | null;
  error: LoadError | null;
}

type ListEvent =
  | { type: 'loading' }
  | { type: 'loaded'; result: PagedResult<RequestDto> }
  | { type: 'failed'; error: LoadError }
  | { type: 'replaced'; request: RequestDto };

// The same defaults as the API: first page, 20 requests, newest first.
const DEFAULT_QUERY: RequestQuery = { page: 1, pageSize: 20, sortBy: 'CreatedAt', sortDirection: 'Desc' };

// A search request is sent this long after the last key press, not on every character.
export const SEARCH_DEBOUNCE_MS = 300;

// How long a row that another user changed stays highlighted after a 409.
export const HIGHLIGHT_MS = 3000;

// The first direction when sorting by a new field: newest and most urgent first, titles A to Z.
const FIRST_DIRECTION: Record<RequestSortField, SortDirection> = {
  CreatedAt: 'Desc',
  Priority: 'Desc',
  Title: 'Asc',
};

// The dates are yyyy-MM-dd text, so comparing them as text compares the days.
function dateRangeValidator(group: AbstractControl): ValidationErrors | null {
  const { createdFrom, createdTo } = group.value as { createdFrom: string; createdTo: string };
  return createdFrom && createdTo && createdFrom > createdTo ? { dateRange: true } : null;
}

@Component({
  selector: 'app-request-list',
  imports: [ReactiveFormsModule, DatePipe, DecimalPipe, NamePicker, StatusEditor, RequestSummary, StatusHistory],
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
  // A reversed date range is caught here, before any request is sent.
  protected readonly filters = inject(FormBuilder).nonNullable.group(
    {
      status: '',
      priority: '',
      organizationName: '',
      assignedTo: '',
      createdFrom: '',
      createdTo: '',
    },
    { validators: dateRangeValidator },
  );

  // The names suggested under the organization and assignee fields. If they cannot be loaded,
  // the fields still work as plain text.
  protected readonly organizations = toSignal(
    this.api.getOrganizations().pipe(catchError(() => of<string[]>([]))),
    { initialValue: [] },
  );
  protected readonly assignees = toSignal(this.api.getAssignees().pipe(catchError(() => of<string[]>([]))), {
    initialValue: [],
  });

  // Free-text search in the title or the organization name. Sent while typing, after a pause.
  protected readonly search = new FormControl('', { nonNullable: true });

  // The query the list shows. Every user action emits a new query.
  private readonly query$ = new BehaviorSubject<RequestQuery>(DEFAULT_QUERY);
  protected readonly query = toSignal(this.query$, { requireSync: true });

  // A request returned by a status update. It replaces its row without reloading the page.
  private readonly replaced$ = new Subject<RequestDto>();

  protected readonly view = toSignal(
    merge(
      // switchMap unsubscribes from the previous request, so HttpClient cancels it
      // and a slow old response can never replace a newer one.
      this.query$.pipe(switchMap((query) => this.load(query))),
      this.replaced$.pipe(map((request): ListEvent => ({ type: 'replaced', request }))),
    ).pipe(scan(reduce, { loading: true, result: null, error: null } as ListView)),
    { requireSync: true },
  );

  // The name saved with each status change (see decision 10). Kept only while the page is open.
  protected readonly changedBy = signal('');
  protected readonly updateResult = signal<StatusUpdateResult | null>(null);
  protected readonly highlightedId = signal<number | null>(null);
  // The requests whose update is being saved. Their row shows "שומר…" and cannot send again.
  protected readonly savingIds = signal<ReadonlySet<number>>(new Set());

  // Increased when a status changes, so the summary loads the new counts.
  protected readonly summaryVersion = signal(0);
  // The request whose history is open under its row. One at a time.
  protected readonly openHistoryId = signal<number | null>(null);
  private highlightTimer?: ReturnType<typeof setTimeout>;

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

    inject(DestroyRef).onDestroy(() => clearTimeout(this.highlightTimer));
  }

  // Sent from the list and not from the row: the row may leave the screen before the server answers
  // (another page, filter or search), but the list stays, so the result is always shown.
  // Not cancelled by later actions: the update is a change the user made, and it must finish.
  private readonly changedByField = viewChild.required<ElementRef<HTMLInputElement>>('changedByField');

  // Set when Update was clicked without a name. The field turns red until a name is typed.
  protected readonly nameRequired = signal(false);

  // Takes the user to the updater name field, which is far from the row that was clicked.
  protected askForName(): void {
    this.nameRequired.set(true);
    this.changedByField().nativeElement.focus();
  }

  protected setChangedBy(value: string): void {
    this.changedBy.set(value);
    if (value.trim()) {
      this.nameRequired.set(false);
    }
  }

  protected updateStatus(request: RequestDto, status: RequestStatus): void {
    if (this.savingIds().has(request.id)) {
      return; // a second click while the first update is saving
    }
    this.setSaving(request.id, true);
    this.api
      .updateStatus(request.id, { status, rowVersion: request.rowVersion, changedBy: this.changedBy().trim() })
      .pipe(finalize(() => this.setSaving(request.id, false)))
      .subscribe({
        next: (updated) => this.statusUpdated(toUpdatedResult(updated)),
        error: (error: unknown) => this.statusUpdated(toUpdateResult(request, status, error)),
      });
  }

  // The row shows the request as the server returned it, so the next update sends the current rowVersion.
  // After a 409 the row shows the other user's change, highlighted, and the user decides again.
  private statusUpdated(result: StatusUpdateResult): void {
    this.updateResult.set(result);
    if (!result.request) {
      return;
    }
    this.replaced$.next(result.request);
    // After a success or a 409 the data on the server changed, so the counts did too.
    this.summaryVersion.update((version) => version + 1);
    if (!result.ok) {
      this.highlight(result.request.id);
    }
  }

  protected toggleHistory(id: number): void {
    this.openHistoryId.update((open) => (open === id ? null : id));
  }

  protected dismissResult(): void {
    this.updateResult.set(null);
  }

  private setSaving(id: number, saving: boolean): void {
    this.savingIds.update((ids) => {
      const next = new Set(ids);
      if (saving) {
        next.add(id);
      } else {
        next.delete(id);
      }
      return next;
    });
  }

  private highlight(id: number): void {
    clearTimeout(this.highlightTimer);
    this.highlightedId.set(id);
    this.highlightTimer = setTimeout(() => this.highlightedId.set(null), HIGHLIGHT_MS);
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
    if (this.filters.invalid) {
      return;
    }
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

  // Any change to the query loads other rows, so an open history closes.
  private update(changes: Partial<RequestQuery>): void {
    this.openHistoryId.set(null);
    this.query$.next({ ...this.query$.value, ...changes });
  }

  private load(query: RequestQuery): Observable<ListEvent> {
    return this.api.getRequests(query).pipe(
      map((result): ListEvent => ({ type: 'loaded', result })),
      // Inside switchMap: an error ends only this request, and the list keeps working.
      catchError((error: unknown) =>
        of<ListEvent>({ type: 'failed', error: toLoadError(error, 'אירעה שגיאה בטעינת הפניות') }),
      ),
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
    case 'replaced':
      // The row stays where it is, even if it no longer matches the filter, so it does not disappear
      // under the user's hand. The next load shows the list as the server sorts and filters it.
      return view.result
        ? {
            ...view,
            result: {
              ...view.result,
              items: view.result.items.map((item) => (item.id === event.request.id ? event.request : item)),
            },
          }
        : view;
  }
}
