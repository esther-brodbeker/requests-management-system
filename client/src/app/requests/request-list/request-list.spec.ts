import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject, of } from 'rxjs';
import { endOfLocalDay, startOfLocalDay } from '../request-labels';
import {
  PagedResult,
  RequestDto,
  RequestQuery,
  RequestSummary,
  StatusHistoryEntry,
  UpdateStatusRequest,
} from '../request.models';
import { RequestsApiService } from '../requests-api.service';
import { HIGHLIGHT_MS, RequestList, SEARCH_DEBOUNCE_MS } from './request-list';

// Stands in for the API: every call returns a Subject, so a test decides when and how each response arrives.
class FakeRequestsApi {
  readonly calls: { query: RequestQuery; response: Subject<PagedResult<RequestDto>> }[] = [];

  getRequests(query: RequestQuery) {
    const response = new Subject<PagedResult<RequestDto>>();
    this.calls.push({ query, response });
    return response;
  }

  get last() {
    return this.calls[this.calls.length - 1];
  }

  readonly updates: { id: number; body: UpdateStatusRequest; response: Subject<RequestDto> }[] = [];

  updateStatus(id: number, body: UpdateStatusRequest) {
    const response = new Subject<RequestDto>();
    this.updates.push({ id, body, response });
    return response;
  }

  // The summary and the history are separate components with their own tests. Here only the calls count.
  summaryCalls = 0;
  readonly historyCalls: number[] = [];

  getSummary() {
    this.summaryCalls++;
    return new Subject<RequestSummary>();
  }

  getHistory(id: number) {
    this.historyCalls.push(id);
    return new Subject<StatusHistoryEntry[]>();
  }

  getOrganizations() {
    return of(['ברק תעשיות', 'חברת ברק ייעוץ']);
  }

  getAssignees() {
    return of(['דנה כהן', 'משה לוי']);
  }
}

function request(id: number, overrides: Partial<RequestDto> = {}): RequestDto {
  return {
    id,
    title: `פנייה ${id}`,
    organizationName: 'ארגון',
    status: 'InProgress',
    priority: 'High',
    assignedTo: null,
    createdAt: '2026-11-30T10:00:00Z',
    updatedAt: '2026-11-30T12:00:00Z',
    rowVersion: 'AAAAAAAAB9E=',
    ...overrides,
  };
}

function page(items: RequestDto[], pageNumber = 1, totalCount = 45, pageSize = 20): PagedResult<RequestDto> {
  return { items, page: pageNumber, pageSize, totalCount, totalPages: Math.ceil(totalCount / pageSize) };
}

describe('RequestList', () => {
  let fixture: ComponentFixture<RequestList>;
  let api: FakeRequestsApi;

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';
  const element = <T extends Element>(selector: string) =>
    (fixture.nativeElement as HTMLElement).querySelector<T>(selector);
  const button = (label: string) =>
    Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('button')).find(
      (b) => b.textContent?.trim().startsWith(label),
    ) as HTMLButtonElement;

  function respond(result: PagedResult<RequestDto>) {
    api.last.response.next(result);
    fixture.detectChanges();
  }

  // Picks a status in the status editor inside the given element (a row, or the whole list).
  function chooseStatus(scope: Element, status: string) {
    const select = scope.querySelector<HTMLSelectElement>('app-status-editor select')!;
    select.value = status;
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  }

  function setField(name: string, value: string) {
    const field = element<HTMLInputElement | HTMLSelectElement>(`[formControlName="${name}"], #filter-${name}`)!;
    field.value = value;
    field.dispatchEvent(new Event(field instanceof HTMLSelectElement ? 'change' : 'input'));
  }

  beforeEach(() => {
    api = new FakeRequestsApi();
    TestBed.configureTestingModule({
      imports: [RequestList],
      providers: [{ provide: RequestsApiService, useValue: api }],
    });
    fixture = TestBed.createComponent(RequestList);
    fixture.detectChanges();
  });

  it('loads the first page with the default query and shows Loading until the response', () => {
    expect(api.calls.length).toBe(1);
    expect(api.last.query).toEqual({ page: 1, pageSize: 20, sortBy: 'CreatedAt', sortDirection: 'Desc' });
    expect(text()).toContain('טוען פניות…');
  });

  it('shows the rows with Hebrew labels and the pager', () => {
    respond(page([request(1), request(2, { status: 'Completed', priority: 'Low', assignedTo: 'דנה' })]));

    expect(text()).not.toContain('טוען פניות…');
    expect(fixture.nativeElement.querySelectorAll('tbody tr').length).toBe(2);
    expect(text()).toContain('בטיפול');
    expect(text()).toContain('הושלמה');
    expect(text()).toContain('גבוהה');
    expect(text()).toContain('דנה');
    expect(text()).toContain('עמוד 1 מתוך 3 · 45 פניות');
    expect(button('הקודם').disabled).toBe(true);
    expect(button('הבא').disabled).toBe(false);
  });

  it('shows the Empty state with a button that clears the filters', () => {
    respond(page([], 1, 0));

    expect(text()).toContain('לא נמצאו פניות שמתאימות לסינון');
    expect(element('table')).toBeNull();

    button('נקה סינון').click();
    expect(api.calls.length).toBe(2);
  });

  it('shows the Error state with the trace id, and Retry sends the same query again', () => {
    api.last.response.error(
      new HttpErrorResponse({ status: 500, error: { title: 'Server error', traceId: '00-abc-01' } }),
    );
    fixture.detectChanges();

    expect(element('[role="alert"]')?.textContent).toContain('אירעה שגיאה בטעינת הפניות');
    expect(text()).toContain('00-abc-01');

    button('נסה שוב').click();
    fixture.detectChanges();
    expect(api.calls.length).toBe(2);
    expect(api.calls[1].query).toEqual(api.calls[0].query);
    expect(text()).toContain('טוען פניות…');
  });

  it('shows each field message of a 400 response once, without Retry, and a connection message when the server is down', () => {
    api.last.response.error(
      new HttpErrorResponse({
        status: 400,
        error: {
          errors: {
            CreatedFrom: ['CreatedFrom must be earlier than or equal to CreatedTo.'],
            CreatedTo: ['CreatedFrom must be earlier than or equal to CreatedTo.'],
          },
        },
      }),
    );
    fixture.detectChanges();
    expect(text()).toContain('הבקשה לא תקינה:');
    expect(text()).toContain('CreatedFrom must be earlier than or equal to CreatedTo.');
    expect(fixture.nativeElement.querySelectorAll('[role="alert"] li').length).toBe(1);
    expect(button('נסה שוב')).toBeUndefined();

    button('סנן').click();
    api.last.response.error(new HttpErrorResponse({ status: 0 }));
    fixture.detectChanges();
    expect(text()).toContain('אין חיבור לשרת');
    expect(button('נסה שוב')).toBeDefined();
  });

  it('sorts by a column, then reverses the direction, and returns to page 1', () => {
    respond(page([request(1)], 2));

    button('כותרת').click();
    expect(api.last.query).toMatchObject({ sortBy: 'Title', sortDirection: 'Asc', page: 1 });
    respond(page([request(1)]));
    expect(element('th[aria-sort="ascending"]')?.textContent).toContain('כותרת');

    button('כותרת').click();
    expect(api.last.query).toMatchObject({ sortBy: 'Title', sortDirection: 'Desc', page: 1 });

    button('עדיפות').click();
    expect(api.last.query).toMatchObject({ sortBy: 'Priority', sortDirection: 'Desc' });
  });

  it('moves to the next and last page with the same filters and sort, and changes the page size', () => {
    respond(page([request(1)]));

    button('הבא').click();
    expect(api.last.query).toEqual({ page: 2, pageSize: 20, sortBy: 'CreatedAt', sortDirection: 'Desc' });
    respond(page([request(21)], 2));

    button('אחרון').click();
    expect(api.last.query.page).toBe(3);
    respond(page([request(41)], 3));

    const pageSize = element<HTMLSelectElement>('.page-size select')!;
    pageSize.value = '50';
    pageSize.dispatchEvent(new Event('change'));
    expect(api.last.query).toMatchObject({ pageSize: 50, page: 1 });
  });

  it('applies the filters from page 1 and leaves out empty fields', () => {
    respond(page([request(1)], 2));

    setField('status', 'Waiting');
    setField('organizationName', '  אור  ');
    setField('assignedTo', '   ');
    button('סנן').click();

    expect(api.last.query).toEqual({
      page: 1,
      pageSize: 20,
      sortBy: 'CreatedAt',
      sortDirection: 'Desc',
      status: 'Waiting',
      priority: null,
      organizationName: 'אור',
      assignedTo: null,
      createdFrom: null,
      createdTo: null,
    });
  });

  it('blocks a reversed date range with a Hebrew message and sends no request', () => {
    setField('createdFrom', '2026-12-04');
    setField('createdTo', '2026-12-01');
    fixture.detectChanges();

    expect(text()).toContain('תאריך ההתחלה מאוחר מתאריך הסיום');
    expect(button('סנן').disabled).toBe(true);
    element<HTMLFormElement>('form.filters')!.dispatchEvent(new Event('submit'));
    expect(api.calls.length).toBe(1);

    setField('createdTo', '2026-12-04');
    fixture.detectChanges();
    expect(text()).not.toContain('תאריך ההתחלה מאוחר מתאריך הסיום');
    button('סנן').click();
    expect(api.calls.length).toBe(2);
  });

  it('suggests the organization and assignee names from the server under their fields', () => {
    const namesUnder = (id: string) => {
      const field = element<HTMLInputElement>(`#${id}`)!;
      field.dispatchEvent(new Event('focus'));
      fixture.detectChanges();
      return Array.from(fixture.nativeElement.querySelectorAll(`#${id}-names li`)).map((li) =>
        (li as HTMLElement).textContent?.trim(),
      );
    };

    expect(namesUnder('filter-organizationName')).toEqual(['ברק תעשיות', 'חברת ברק ייעוץ']);
    expect(namesUnder('filter-assignedTo')).toEqual(['דנה כהן', 'משה לוי']);
  });

  it('explains under the updater field why the status cannot be updated yet', () => {
    respond(page([request(1)]));
    expect(element('#changed-by-hint')?.textContent).toContain('יש למלא קודם את שם המעדכן');

    const name = element<HTMLInputElement>('#changed-by')!;
    name.value = 'דנה';
    name.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(element('#changed-by-hint')).toBeNull();
  });

  it('takes the user to the updater field, marked red, when Update is clicked without a name', () => {
    respond(page([request(1, { status: 'New' })]));
    chooseStatus(fixture.nativeElement, 'InProgress');
    element<HTMLButtonElement>('app-status-editor button')!.click();
    fixture.detectChanges();

    const name = element<HTMLInputElement>('#changed-by')!;
    expect(api.updates.length).toBe(0);
    expect(document.activeElement).toBe(name);
    expect(name.classList).toContain('required');
    expect(name.getAttribute('aria-invalid')).toBe('true');

    name.value = 'דנה';
    name.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(name.classList).not.toContain('required');
  });

  it('sends the date range from the start of the first local day to the end of the last', () => {
    setField('createdFrom', '2026-11-01');
    setField('createdTo', '2026-11-30');
    button('סנן').click();

    expect(api.last.query.createdFrom).toBe(startOfLocalDay('2026-11-01'));
    expect(api.last.query.createdTo).toBe(endOfLocalDay('2026-11-30'));
    expect(new Date(api.last.query.createdFrom!).getHours()).toBe(0);
    expect(new Date(api.last.query.createdTo!).getHours()).toBe(23);
    expect(new Date(api.last.query.createdTo!).getMilliseconds()).toBe(999);
  });

  it('cancels the previous request, so its late response is not shown', () => {
    respond(page([request(1)]));
    button('הבא').click();
    const older = api.last;
    button('אחרון').click();
    const newer = api.last;

    expect(older.response.observed).toBe(false);

    newer.response.next(page([request(41, { title: 'העמוד האחרון' })], 3));
    older.response.next(page([request(21, { title: 'תשובה ישנה' })], 2));
    fixture.detectChanges();

    expect(text()).toContain('העמוד האחרון');
    expect(text()).not.toContain('תשובה ישנה');
  });

  describe('search', () => {
    // A fake clock: the test moves time forward instead of waiting for the debounce.
    beforeEach(() => vi.useFakeTimers());
    afterEach(() => vi.useRealTimers());

    function type(value: string) {
      const input = element<HTMLInputElement>('#search')!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
      fixture.detectChanges();
    }

    function wait(ms: number) {
      vi.advanceTimersByTime(ms);
      fixture.detectChanges();
    }

    it('sends one request with the full text, from page 1, only after the pause', () => {
      respond(page([request(1)], 2));

      type('ת');
      wait(100);
      type('תש');
      wait(100);
      type('תשלום');
      wait(SEARCH_DEBOUNCE_MS - 1);
      expect(api.calls.length).toBe(1);

      wait(1);
      expect(api.calls.length).toBe(2);
      expect(api.last.query).toMatchObject({ search: 'תשלום', page: 1, sortBy: 'CreatedAt' });
    });

    it('ignores spaces around the text, so the same search is not sent again', () => {
      type('  תשלום ');
      wait(SEARCH_DEBOUNCE_MS);
      expect(api.last.query.search).toBe('תשלום');

      type('תשלום   ');
      wait(SEARCH_DEBOUNCE_MS);
      expect(api.calls.length).toBe(2);
    });

    it('sends a request without the search when the text is deleted', () => {
      type('תשלום');
      wait(SEARCH_DEBOUNCE_MS);

      type('');
      wait(SEARCH_DEBOUNCE_MS);
      expect(api.calls.length).toBe(3);
      expect(api.last.query.search).toBeNull();
    });

    it('cancels the previous search, so its late response is not shown', () => {
      type('תש');
      wait(SEARCH_DEBOUNCE_MS);
      const older = api.last;

      type('תשלום');
      wait(SEARCH_DEBOUNCE_MS);
      const newer = api.last;
      expect(older.response.observed).toBe(false);

      newer.response.next(page([request(2, { title: 'תוצאת החיפוש האחרון' })], 1, 1));
      older.response.next(page([request(1, { title: 'תוצאה ישנה' })], 1, 1));
      fixture.detectChanges();

      expect(text()).toContain('תוצאת החיפוש האחרון');
      expect(text()).not.toContain('תוצאה ישנה');
    });

    it('keeps the search when filtering and paging', () => {
      type('תשלום');
      wait(SEARCH_DEBOUNCE_MS);
      respond(page([request(1)]));

      setField('status', 'Waiting');
      button('סנן').click();
      expect(api.last.query).toMatchObject({ search: 'תשלום', status: 'Waiting', page: 1 });
      respond(page([request(1)]));

      button('הבא').click();
      expect(api.last.query).toMatchObject({ search: 'תשלום', status: 'Waiting', page: 2 });
    });

    it('shows the searched text when nothing is found, and Clear removes the search in one request', () => {
      type('אין כזה');
      wait(SEARCH_DEBOUNCE_MS);
      respond(page([], 1, 0));
      expect(text()).toContain('לא נמצאו פניות עבור "אין כזה"');

      button('נקה סינון').click();
      wait(SEARCH_DEBOUNCE_MS);

      expect(api.calls.length).toBe(3);
      expect(api.last.query.search).toBeNull();
      expect(element<HTMLInputElement>('#search')!.value).toBe('');
    });

    it('clears the search at once with the clear button', () => {
      type('תשלום');
      wait(SEARCH_DEBOUNCE_MS);

      element<HTMLButtonElement>('.clear-search')!.click();
      expect(api.calls.length).toBe(3);
      expect(api.last.query).toMatchObject({ search: null, page: 1 });

      wait(SEARCH_DEBOUNCE_MS);
      expect(api.calls.length).toBe(3);
      fixture.detectChanges();
      expect(element('.clear-search')).toBeNull();
    });
  });

  describe('status update', () => {
    function typeName(name: string) {
      const field = element<HTMLInputElement>('#changed-by')!;
      field.value = name;
      field.dispatchEvent(new Event('input'));
      fixture.detectChanges();
    }

    const row = (id: number) =>
      Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr')).find(
        (tr) => tr.querySelector('td')?.textContent?.trim() === String(id),
      ) as HTMLTableRowElement;
    const updateButton = (id: number) => row(id).querySelector<HTMLButtonElement>('app-status-editor button')!;

    afterEach(() => vi.useRealTimers());

    it('replaces the row with the updated request and shows a message, without reloading the list', () => {
      respond(page([request(1, { status: 'New' }), request(2)]));
      typeName('דנה');
      chooseStatus(row(1), 'InProgress');
      updateButton(1).click();

      expect(api.updates[0].body).toEqual({ status: 'InProgress', rowVersion: 'AAAAAAAAB9E=', changedBy: 'דנה' });

      api.updates[0].response.next(request(1, { status: 'InProgress', rowVersion: 'AAAAAAAAB9I=' }));
      api.updates[0].response.complete();
      fixture.detectChanges();

      expect(api.calls.length).toBe(1);
      expect(row(1).querySelector('.badge')?.textContent?.trim()).toBe('בטיפול');
      expect(element('[role="status"].update-result')?.textContent).toContain("פנייה 1 עודכנה ל'בטיפול'");

      button('✕').click();
      fixture.detectChanges();
      expect(element('.update-result')).toBeNull();
    });

    it('after a 409 shows the current request, highlighted, and the next update sends its row version', () => {
      vi.useFakeTimers();
      respond(page([request(1, { status: 'New' })]));
      typeName('דנה');
      chooseStatus(row(1), 'InProgress');
      updateButton(1).click();

      const current = request(1, { status: 'Waiting', rowVersion: 'AAAAAAAAB9X=' });
      api.updates[0].response.error(
        new HttpErrorResponse({ status: 409, error: { title: 'Conflict', currentRequest: current } }),
      );
      fixture.detectChanges();

      expect(element('[role="alert"].update-result')?.textContent).toContain('עודכנה בינתיים על ידי משתמש אחר');
      expect(row(1).querySelector('.badge')?.textContent?.trim()).toBe('ממתינה');
      expect(row(1).classList).toContain('highlighted');
      expect(api.updates.length).toBe(1);

      vi.advanceTimersByTime(HIGHLIGHT_MS);
      fixture.detectChanges();
      expect(row(1).classList).not.toContain('highlighted');

      chooseStatus(row(1), 'InProgress');
      updateButton(1).click();
      expect(api.updates[1].body).toEqual({ status: 'InProgress', rowVersion: 'AAAAAAAAB9X=', changedBy: 'דנה' });
    });
  });

  describe('status update from the list', () => {
    function startUpdate() {
      respond(page([request(1, { status: 'New' })]));
      const name = element<HTMLInputElement>('#changed-by')!;
      name.value = 'דנה';
      name.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      chooseStatus(fixture.nativeElement, 'InProgress');
      element<HTMLButtonElement>('app-status-editor button')!.click();
      fixture.detectChanges();
    }

    it('sends one request on a double click and shows the saving state until the answer', () => {
      startUpdate();
      element<HTMLButtonElement>('app-status-editor button')!.click();
      fixture.detectChanges();

      expect(api.updates.length).toBe(1);
      expect(element('app-status-editor button')?.textContent?.trim()).toBe('שומר…');

      api.updates[0].response.error(new HttpErrorResponse({ status: 500 }));
      fixture.detectChanges();
      expect(element('app-status-editor button')?.textContent?.trim()).toBe('עדכן');
    });

    it('shows the result and reloads the summary even when the row left the screen before the answer', () => {
      const warn = vi.spyOn(console, 'warn');
      startUpdate();
      const summaryCalls = api.summaryCalls;

      button('הבא').click();
      respond(page([request(21)], 2));
      api.updates[0].response.next(request(1, { status: 'InProgress', rowVersion: 'AAAAAAAAB9I=' }));
      api.updates[0].response.complete();
      fixture.detectChanges();

      expect(element('[role="status"].update-result')?.textContent).toContain("פנייה 1 עודכנה ל'בטיפול'");
      expect(api.summaryCalls).toBe(summaryCalls + 1);
      expect(warn).not.toHaveBeenCalled();
    });
  });

  describe('summary and history', () => {
    const historyButton = (id: number) =>
      element<HTMLTableRowElement>('tbody')!
        .querySelectorAll<HTMLButtonElement>('.history-toggle')
        .item([1, 2].indexOf(id));
    const openHistories = () =>
      Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('tr.history-row')).map((tr) => tr.id);

    it('opens the history under a row, closes it, and keeps only one open', () => {
      respond(page([request(1), request(2)]));

      historyButton(1).click();
      fixture.detectChanges();
      expect(openHistories()).toEqual(['history-1']);
      expect(historyButton(1).getAttribute('aria-expanded')).toBe('true');
      expect(api.historyCalls).toEqual([1]);

      historyButton(1).click();
      fixture.detectChanges();
      expect(openHistories()).toEqual([]);
      expect(historyButton(1).getAttribute('aria-expanded')).toBe('false');

      historyButton(1).click();
      historyButton(2).click();
      fixture.detectChanges();
      expect(openHistories()).toEqual(['history-2']);
    });

    it('loads the summary again after a status update', () => {
      respond(page([request(1, { status: 'New' })]));
      expect(api.summaryCalls).toBe(1);

      const name = element<HTMLInputElement>('#changed-by')!;
      name.value = 'דנה';
      name.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      chooseStatus(fixture.nativeElement, 'InProgress');
      element<HTMLButtonElement>('app-status-editor button')!.click();
      api.updates[0].response.next(request(1, { status: 'InProgress', rowVersion: 'AAAAAAAAB9I=' }));
      fixture.detectChanges();

      expect(api.summaryCalls).toBe(2);
      expect(api.calls.length).toBe(1);
    });

    it('closes the open history when moving to another page', () => {
      respond(page([request(1), request(2)]));
      historyButton(1).click();
      fixture.detectChanges();

      button('הבא').click();
      respond(page([request(21), request(22)], 2));

      expect(openHistories()).toEqual([]);
      expect(api.last.query.page).toBe(2);
    });
  });
});
