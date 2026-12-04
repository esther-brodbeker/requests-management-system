import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  BulkUpdateStatusRequest,
  BulkUpdateStatusResponse,
  PagedResult,
  RequestDto,
  RequestQuery,
  RequestSummary,
  StatusHistoryEntry,
  UpdateStatusRequest,
} from './request.models';

// All communication with the requests API. Components call this service and never use HttpClient directly.
// Errors are not handled here: each screen decides how to show them (for example a 409 Conflict).
@Injectable({ providedIn: 'root' })
export class RequestsApiService {
  private readonly http = inject(HttpClient);

  // Relative URL: the dev server proxy (proxy.conf.json) forwards /api to the API.
  private readonly baseUrl = '/api/requests';

  getRequests(query: RequestQuery): Observable<PagedResult<RequestDto>> {
    return this.http.get<PagedResult<RequestDto>>(this.baseUrl, { params: toParams(query) });
  }

  getSummary(): Observable<RequestSummary> {
    return this.http.get<RequestSummary>(`${this.baseUrl}/summary`);
  }

  // The organization names, sorted, for the organization filter.
  getOrganizations(): Observable<string[]> {
    return this.http.get<string[]>(`${this.baseUrl}/organizations`);
  }

  // The assignee names, sorted, for the assignee filter.
  getAssignees(): Observable<string[]> {
    return this.http.get<string[]>(`${this.baseUrl}/assignees`);
  }

  getHistory(id: number): Observable<StatusHistoryEntry[]> {
    return this.http.get<StatusHistoryEntry[]>(`${this.baseUrl}/${id}/history`);
  }

  updateStatus(id: number, body: UpdateStatusRequest): Observable<RequestDto> {
    return this.http.patch<RequestDto>(`${this.baseUrl}/${id}/status`, body);
  }

  bulkUpdateStatus(body: BulkUpdateStatusRequest): Observable<BulkUpdateStatusResponse> {
    return this.http.post<BulkUpdateStatusResponse>(`${this.baseUrl}/bulk-status`, body);
  }
}

// Empty values (undefined, null, blank text) are left out, so the server applies its defaults.
function toParams(query: RequestQuery): HttpParams {
  let params = new HttpParams();
  for (const [name, value] of Object.entries(query)) {
    if (value === undefined || value === null || String(value).trim() === '') {
      continue;
    }
    params = params.set(name, String(value));
  }
  return params;
}
