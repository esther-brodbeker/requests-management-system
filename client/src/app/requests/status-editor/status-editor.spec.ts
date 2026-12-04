import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { RequestDto, UpdateStatusRequest } from '../request.models';
import { RequestsApiService } from '../requests-api.service';
import { StatusEditor, StatusUpdateResult, toUpdateResult } from './status-editor';

// Stands in for the API: every call returns a Subject, so a test decides when and how the response arrives.
class FakeRequestsApi {
  readonly calls: { id: number; body: UpdateStatusRequest; response: Subject<RequestDto> }[] = [];

  updateStatus(id: number, body: UpdateStatusRequest) {
    const response = new Subject<RequestDto>();
    this.calls.push({ id, body, response });
    return response;
  }
}

function request(overrides: Partial<RequestDto> = {}): RequestDto {
  return {
    id: 7,
    title: 'פנייה 7',
    organizationName: 'ארגון',
    status: 'New',
    priority: 'High',
    assignedTo: null,
    createdAt: '2026-11-30T10:00:00Z',
    updatedAt: '2026-11-30T12:00:00Z',
    rowVersion: 'AAAAAAAAB9E=',
    ...overrides,
  };
}

const httpError = (status: number, error: unknown = null) => new HttpErrorResponse({ status, error });

describe('StatusEditor', () => {
  let fixture: ComponentFixture<StatusEditor>;
  let api: FakeRequestsApi;
  let results: StatusUpdateResult[];

  const element = <T extends Element>(selector: string) =>
    (fixture.nativeElement as HTMLElement).querySelector<T>(selector);
  const select = () => element<HTMLSelectElement>('select')!;
  const saveButton = () => element<HTMLButtonElement>('button')!;
  const optionLabels = () => Array.from(select().options).map((o) => o.textContent?.trim());

  function render(value: RequestDto, changedBy = 'דנה') {
    fixture.componentRef.setInput('request', value);
    fixture.componentRef.setInput('changedBy', changedBy);
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = new FakeRequestsApi();
    results = [];
    TestBed.configureTestingModule({
      imports: [StatusEditor],
      providers: [{ provide: RequestsApiService, useValue: api }],
    });
    fixture = TestBed.createComponent(StatusEditor);
    fixture.componentInstance.finished.subscribe((result) => results.push(result));
  });

  it('offers only the statuses the request can move to, and nothing for a completed request', () => {
    render(request({ status: 'New' }));
    expect(optionLabels()).toEqual(['בטיפול']);

    render(request({ status: 'InProgress' }));
    expect(optionLabels()).toEqual(['ממתינה', 'הושלמה']);

    render(request({ status: 'Waiting' }));
    expect(optionLabels()).toEqual(['בטיפול']);

    render(request({ status: 'Completed' }));
    expect(element('select')).toBeNull();
    expect(element('button')).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('—');
  });

  it('disables the button until the updater name is filled in', () => {
    render(request(), '');
    expect(saveButton().disabled).toBe(true);

    render(request(), '   ');
    expect(saveButton().disabled).toBe(true);

    render(request(), 'דנה');
    expect(saveButton().disabled).toBe(false);
  });

  it('sends the chosen status with the row version and the trimmed name, and reports the success', () => {
    render(request({ status: 'InProgress' }), '  דנה כהן ');
    select().value = 'Completed';
    select().dispatchEvent(new Event('change'));
    saveButton().click();

    expect(api.calls.length).toBe(1);
    expect(api.calls[0].id).toBe(7);
    expect(api.calls[0].body).toEqual({ status: 'Completed', rowVersion: 'AAAAAAAAB9E=', changedBy: 'דנה כהן' });

    const updated = request({ status: 'Completed', rowVersion: 'AAAAAAAAB9I=' });
    api.calls[0].response.next(updated);
    api.calls[0].response.complete();

    expect(results).toEqual([{ ok: true, message: "פנייה 7 עודכנה ל'הושלמה'", request: updated }]);
  });

  it('shows the saving state and sends only one request on a double click', () => {
    render(request());
    saveButton().click();
    saveButton().click();
    fixture.detectChanges();

    expect(api.calls.length).toBe(1);
    expect(saveButton().textContent?.trim()).toBe('שומר…');
    expect(saveButton().disabled).toBe(true);
    expect(select().disabled).toBe(true);

    api.calls[0].response.error(httpError(500));
    fixture.detectChanges();

    expect(saveButton().textContent?.trim()).toBe('עדכן');
    expect(saveButton().disabled).toBe(false);
    expect(select().disabled).toBe(false);
  });

  it('reports a 409 with the current status and returns the current request, without sending again', () => {
    render(request({ status: 'New' }));
    saveButton().click();
    const current = request({ status: 'Waiting', rowVersion: 'AAAAAAAAB9X=' });
    api.calls[0].response.error(httpError(409, { title: 'Conflict', currentRequest: current }));

    expect(api.calls.length).toBe(1);
    expect(results).toEqual([
      {
        ok: false,
        message: "פנייה 7 עודכנה בינתיים על ידי משתמש אחר. הסטטוס הנוכחי: 'ממתינה'. בדקו ובחרו שוב",
        request: current,
      },
    ]);
  });

  it('explains an invalid transition with the statuses the server allows', () => {
    const error = httpError(400, { currentStatus: 'InProgress', allowedStatuses: ['Waiting', 'Completed'] });
    expect(toUpdateResult(request(), 'New', error)).toEqual({
      ok: false,
      message: "לא ניתן לעבור מ'בטיפול' ל'חדשה'. אפשר לעבור ל: ממתינה, הושלמה",
    });

    const fromCompleted = httpError(400, { currentStatus: 'Completed', allowedStatuses: [] });
    expect(toUpdateResult(request(), 'InProgress', fromCompleted).message).toBe(
      "לא ניתן לעבור מ'הושלמה' ל'בטיפול'. אין מעבר אפשרי מהסטטוס הזה",
    );
  });

  it('maps validation, not found, connection and server errors to messages', () => {
    const validation = httpError(400, {
      errors: { ChangedBy: ['ChangedBy is required.'], Status: ['Status is invalid.'] },
    });
    expect(toUpdateResult(request(), 'InProgress', validation)).toEqual({
      ok: false,
      message: 'הבקשה לא תקינה:',
      details: ['ChangedBy is required.', 'Status is invalid.'],
    });

    expect(toUpdateResult(request(), 'InProgress', httpError(404)).message).toBe('פנייה 7 לא נמצאה');
    expect(toUpdateResult(request(), 'InProgress', httpError(0)).message).toBe('אין חיבור לשרת. הסטטוס לא עודכן');
    expect(toUpdateResult(request(), 'InProgress', httpError(502)).message).toBe('אין חיבור לשרת. הסטטוס לא עודכן');
    expect(toUpdateResult(request(), 'InProgress', httpError(500, { traceId: '00-abc-01' }))).toEqual({
      ok: false,
      message: 'עדכון פנייה 7 נכשל',
      traceId: '00-abc-01',
    });
  });
});
