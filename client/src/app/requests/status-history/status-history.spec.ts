import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { RequestDto, StatusHistoryEntry } from '../request.models';
import { RequestsApiService } from '../requests-api.service';
import { StatusHistory } from './status-history';

// Stands in for the API: every call returns a Subject, so a test decides when and how the response arrives.
class FakeRequestsApi {
  readonly calls: { id: number; response: Subject<StatusHistoryEntry[]> }[] = [];

  getHistory(id: number) {
    const response = new Subject<StatusHistoryEntry[]>();
    this.calls.push({ id, response });
    return response;
  }
}

function request(overrides: Partial<RequestDto> = {}): RequestDto {
  return {
    id: 7,
    title: 'פנייה 7',
    organizationName: 'ארגון',
    status: 'Waiting',
    priority: 'High',
    assignedTo: null,
    createdAt: '2026-11-30T10:00:00Z',
    updatedAt: '2026-11-30T12:00:00Z',
    rowVersion: 'AAAAAAAAB9E=',
    ...overrides,
  };
}

const entries: StatusHistoryEntry[] = [
  { id: 1, previousStatus: 'New', newStatus: 'InProgress', changedAt: '2026-11-30T10:30:00Z', changedBy: 'דנה' },
  { id: 2, previousStatus: 'InProgress', newStatus: 'Waiting', changedAt: '2026-11-30T12:00:00Z', changedBy: 'יוסי' },
];

describe('StatusHistory', () => {
  let fixture: ComponentFixture<StatusHistory>;
  let api: FakeRequestsApi;

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';
  const rows = () =>
    Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr')).map((tr) =>
      Array.from(tr.querySelectorAll('td')).map((td) => td.textContent?.trim()),
    );

  beforeEach(() => {
    api = new FakeRequestsApi();
    TestBed.configureTestingModule({
      imports: [StatusHistory],
      providers: [{ provide: RequestsApiService, useValue: api }],
    });
    fixture = TestBed.createComponent(StatusHistory);
    fixture.componentRef.setInput('request', request());
    fixture.detectChanges();
  });

  it('shows Loading, then the changes in the order they arrived, with Hebrew labels and the updater', () => {
    expect(api.calls.map((c) => c.id)).toEqual([7]);
    expect(text()).toContain('טוען היסטוריה…');

    api.calls[0].response.next(entries);
    fixture.detectChanges();

    expect(text()).not.toContain('טוען היסטוריה…');
    const local = (iso: string) => new Date(iso).toLocaleString('en-GB', { dateStyle: 'short', timeStyle: 'short' });
    expect(rows()).toEqual([
      [local(entries[0].changedAt).replace(',', ''), 'חדשה', 'בטיפול', 'דנה'],
      [local(entries[1].changedAt).replace(',', ''), 'בטיפול', 'ממתינה', 'יוסי'],
    ]);
  });

  it('shows the Empty state for a request that never changed', () => {
    api.calls[0].response.next([]);
    fixture.detectChanges();

    expect(text()).toContain('לא נרשמו שינויי סטטוס לפנייה זו');
    expect(fixture.nativeElement.querySelector('table')).toBeNull();
  });

  it('shows "not found" for a 404, and Retry loads again', () => {
    api.calls[0].response.error(new HttpErrorResponse({ status: 404 }));
    fixture.detectChanges();

    const alert = fixture.nativeElement.querySelector('[role="alert"]') as HTMLElement;
    expect(alert.textContent).toContain('הפנייה לא נמצאה');

    (alert.querySelector('button') as HTMLButtonElement).click();
    expect(api.calls.length).toBe(2);
    api.calls[1].response.next(entries);
    fixture.detectChanges();
    expect(rows().length).toBe(2);
  });

  it('loads again when the request is replaced with a new row version', () => {
    api.calls[0].response.next(entries);
    fixture.detectChanges();

    fixture.componentRef.setInput('request', request({ status: 'InProgress', rowVersion: 'AAAAAAAAB9I=' }));
    fixture.detectChanges();

    expect(api.calls.map((c) => c.id)).toEqual([7, 7]);
    expect(rows().length).toBe(2); // the old changes stay until the new ones arrive
  });
});
