import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ProblemDetails, RequestDto, RequestSummary } from './request.models';
import { RequestsApiService } from './requests-api.service';

describe('RequestsApiService', () => {
  let service: RequestsApiService;
  let http: HttpTestingController;

  const request: RequestDto = {
    id: 5,
    title: 'Printer is broken',
    organizationName: 'Org',
    status: 'InProgress',
    priority: 'High',
    assignedTo: null,
    createdAt: '2026-01-01T10:00:00',
    updatedAt: '2026-01-02T10:00:00',
    rowVersion: 'AAAAAAAAB9E=',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(RequestsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  // Fails the test if the service sent a request the test did not expect.
  afterEach(() => http.verify());

  it('getRequests sends every query parameter by the name the API expects', () => {
    service
      .getRequests({
        page: 2,
        pageSize: 50,
        status: 'New',
        priority: 'High',
        organizationName: 'Org',
        assignedTo: 'Dana',
        createdFrom: '2026-01-01',
        createdTo: '2026-01-31',
        search: 'printer',
        sortBy: 'Title',
        sortDirection: 'Asc',
      })
      .subscribe();

    const req = http.expectOne((r) => r.url === '/api/requests');
    expect(req.request.method).toBe('GET');
    expect(req.request.params.toString()).toBe(
      'page=2&pageSize=50&status=New&priority=High&organizationName=Org&assignedTo=Dana' +
        '&createdFrom=2026-01-01&createdTo=2026-01-31&search=printer&sortBy=Title&sortDirection=Asc',
    );
    req.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('getRequests leaves out empty values, so the server applies its defaults', () => {
    service
      .getRequests({ page: 1, status: null, search: '   ', organizationName: '', assignedTo: undefined })
      .subscribe();

    const req = http.expectOne((r) => r.url === '/api/requests');
    expect(req.request.params.keys()).toEqual(['page']);
    req.flush({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 });
  });

  it('getSummary returns the summary from GET /requests/summary', () => {
    const summary: RequestSummary = {
      totalCount: 3,
      byStatus: [{ status: 'New', count: 3 }],
      byPriority: [{ priority: 'Low', count: 3 }],
    };
    let result: RequestSummary | undefined;
    service.getSummary().subscribe((value) => (result = value));

    const req = http.expectOne('/api/requests/summary');
    expect(req.request.method).toBe('GET');
    req.flush(summary);
    expect(result).toEqual(summary);
  });

  it('getOrganizations calls GET /requests/organizations', () => {
    let result: string[] | undefined;
    service.getOrganizations().subscribe((names) => (result = names));

    const req = http.expectOne('/api/requests/organizations');
    expect(req.request.method).toBe('GET');
    req.flush(['ברק תעשיות']);
    expect(result).toEqual(['ברק תעשיות']);
  });

  it('getAssignees calls GET /requests/assignees', () => {
    service.getAssignees().subscribe();

    const req = http.expectOne('/api/requests/assignees');
    expect(req.request.method).toBe('GET');
    req.flush(['דנה']);
  });

  it('getHistory calls GET /requests/{id}/history', () => {
    service.getHistory(5).subscribe();

    const req = http.expectOne('/api/requests/5/history');
    expect(req.request.method).toBe('GET');
    req.flush([]);
  });

  it('updateStatus sends PATCH with status, rowVersion and changedBy', () => {
    const body = { status: 'Completed' as const, rowVersion: request.rowVersion, changedBy: 'Dana' };
    service.updateStatus(5, body).subscribe();

    const req = http.expectOne('/api/requests/5/status');
    expect(req.request.method).toBe('PATCH');
    expect(req.request.body).toEqual(body);
    req.flush({ ...request, status: 'Completed' });
  });

  it('updateStatus passes a 409 Conflict to the caller with the current request', () => {
    let error: HttpErrorResponse | undefined;
    service
      .updateStatus(5, { status: 'Completed', rowVersion: request.rowVersion, changedBy: 'Dana' })
      .subscribe({ error: (e: HttpErrorResponse) => (error = e) });

    const problem: ProblemDetails = { status: 409, title: 'The request was changed by someone else.', currentRequest: request };
    http.expectOne('/api/requests/5/status').flush(problem, { status: 409, statusText: 'Conflict' });

    expect(error?.status).toBe(409);
    expect((error?.error as ProblemDetails).currentRequest).toEqual(request);
  });

  it('bulkUpdateStatus sends POST /requests/bulk-status with the body', () => {
    const body = { status: 'Waiting' as const, changedBy: 'Dana', items: [{ id: 5, rowVersion: request.rowVersion }] };
    service.bulkUpdateStatus(body).subscribe();

    const req = http.expectOne('/api/requests/bulk-status');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(body);
    req.flush({ succeeded: 1, failed: 0, results: [{ id: 5, outcome: 'Updated', request }] });
  });
});
