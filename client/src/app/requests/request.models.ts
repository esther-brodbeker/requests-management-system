// TypeScript models that mirror the API contract (src/Application/Requests).
// Enum values are sent by name ("InProgress"), so they are string unions here.
// Dates arrive as ISO strings and stay strings; components format them for display.

export const REQUEST_STATUSES = ['New', 'InProgress', 'Waiting', 'Completed'] as const;
export type RequestStatus = (typeof REQUEST_STATUSES)[number];

export const REQUEST_PRIORITIES = ['Low', 'Medium', 'High'] as const;
export type RequestPriority = (typeof REQUEST_PRIORITIES)[number];

export const REQUEST_SORT_FIELDS = ['CreatedAt', 'Priority', 'Title'] as const;
export type RequestSortField = (typeof REQUEST_SORT_FIELDS)[number];

export type SortDirection = 'Asc' | 'Desc';

export type UpdateStatusOutcome = 'Updated' | 'NotFound' | 'Conflict' | 'InvalidTransition';

export interface RequestDto {
  id: number;
  title: string;
  organizationName: string;
  status: RequestStatus;
  priority: RequestPriority;
  assignedTo: string | null;
  createdAt: string;
  updatedAt: string;
  // Base64 of the database rowversion. Sent back unchanged when updating (optimistic concurrency).
  rowVersion: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

// Query string of GET /requests. Every field is optional: empty values are not sent,
// so the server applies its defaults (page 1, 20 per page, newest first).
export interface RequestQuery {
  page?: number;
  pageSize?: number;
  status?: RequestStatus | null;
  priority?: RequestPriority | null;
  organizationName?: string | null;
  assignedTo?: string | null;
  createdFrom?: string | null;
  createdTo?: string | null;
  search?: string | null;
  sortBy?: RequestSortField;
  sortDirection?: SortDirection;
}

export interface RequestSummary {
  totalCount: number;
  byStatus: { status: RequestStatus; count: number }[];
  byPriority: { priority: RequestPriority; count: number }[];
}

export interface StatusHistoryEntry {
  id: number;
  previousStatus: RequestStatus;
  newStatus: RequestStatus;
  changedAt: string;
  changedBy: string;
}

export interface UpdateStatusRequest {
  status: RequestStatus;
  rowVersion: string;
  changedBy: string;
}

export interface BulkUpdateStatusRequest {
  status: RequestStatus;
  changedBy: string;
  items: { id: number; rowVersion: string }[];
}

// Fields that do not apply to the outcome are left out of the JSON.
export interface BulkUpdateStatusItemResult {
  id: number;
  outcome: UpdateStatusOutcome;
  request?: RequestDto;
  currentStatus?: RequestStatus;
  allowedStatuses?: RequestStatus[];
}

export interface BulkUpdateStatusResponse {
  succeeded: number;
  failed: number;
  results: BulkUpdateStatusItemResult[];
}

// Every API error is ProblemDetails (RFC 9457). The optional fields depend on the error.
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  traceId?: string;
  // 400 validation errors, by field name.
  errors?: Record<string, string[]>;
  // 409: the request as it is now in the database.
  currentRequest?: RequestDto;
  // 400 for a status change that is not allowed.
  currentStatus?: RequestStatus;
  allowedStatuses?: RequestStatus[];
}
