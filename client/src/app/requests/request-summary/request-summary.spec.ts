import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { RequestSummary as Summary } from '../request.models';
import { RequestsApiService } from '../requests-api.service';
import { RequestSummary } from './request-summary';

// Stands in for the API: every call returns a Subject, so a test decides when and how the response arrives.
class FakeRequestsApi {
  readonly calls: Subject<Summary>[] = [];

  getSummary() {
    const response = new Subject<Summary>();
    this.calls.push(response);
    return response;
  }
}

function summary(totalCount = 200): Summary {
  return {
    totalCount,
    byStatus: [
      { status: 'New', count: 50 },
      { status: 'InProgress', count: 70 },
      { status: 'Waiting', count: 30 },
      { status: 'Completed', count: totalCount - 150 },
    ],
    byPriority: [
      { priority: 'Low', count: 100 },
      { priority: 'Medium', count: 60 },
      { priority: 'High', count: totalCount - 160 },
    ],
  };
}

describe('RequestSummary', () => {
  let fixture: ComponentFixture<RequestSummary>;
  let api: FakeRequestsApi;

  const text = () => (fixture.nativeElement as HTMLElement).textContent?.replace(/\s+/g, ' ') ?? '';
  const button = (label: string) =>
    Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('button')).find(
      (b) => b.textContent?.trim() === label,
    ) as HTMLButtonElement;

  beforeEach(() => {
    api = new FakeRequestsApi();
    TestBed.configureTestingModule({
      imports: [RequestSummary],
      providers: [{ provide: RequestsApiService, useValue: api }],
    });
    fixture = TestBed.createComponent(RequestSummary);
    fixture.detectChanges();
  });

  it('shows Loading, then the total and the counts by status and priority with percentages', () => {
    expect(api.calls.length).toBe(1);
    expect(text()).toContain('טוען סיכום…');

    api.calls[0].next(summary(1234));
    fixture.detectChanges();

    expect(text()).not.toContain('טוען סיכום…');
    expect(text()).toContain('1,234 פניות');
    expect(text()).toContain('חדשה 50 (4.1%)');
    expect(text()).toContain('בטיפול 70 (5.7%)');
    expect(text()).toContain('הושלמה 1,084 (87.8%)');
    expect(text()).toContain('נמוכה 100 (8.1%)');
    expect(text()).toContain('גבוהה 1,074 (87%)');
  });

  it('shows an error, and Retry loads the summary again', () => {
    api.calls[0].error(new HttpErrorResponse({ status: 500, error: { traceId: '00-abc-01' } }));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('לא ניתן לטעון את הסיכום');
    expect(text()).toContain('00-abc-01');

    button('נסה שוב').click();
    expect(api.calls.length).toBe(2);
    api.calls[1].next(summary());
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="alert"]')).toBeNull();
    expect(text()).toContain('200 פניות');
  });

  it('loads again when refresh changes, and ignores the late response of the cancelled load', () => {
    api.calls[0].next(summary(200));
    fixture.detectChanges();

    fixture.componentRef.setInput('refresh', 1);
    fixture.detectChanges();
    fixture.componentRef.setInput('refresh', 2);
    fixture.detectChanges();
    expect(api.calls.length).toBe(3);
    expect(api.calls[1].observed).toBe(false);

    api.calls[2].next(summary(300));
    api.calls[1].next(summary(999));
    fixture.detectChanges();

    expect(text()).toContain('300 פניות');
    expect(text()).not.toContain('999');
  });
});
