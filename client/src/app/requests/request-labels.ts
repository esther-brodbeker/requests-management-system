import { RequestPriority, RequestStatus } from './request.models';

// Hebrew display labels. The API and the code keep the English enum names.
export const STATUS_LABELS: Record<RequestStatus, string> = {
  New: 'חדשה',
  InProgress: 'בטיפול',
  Waiting: 'ממתינה',
  Completed: 'הושלמה',
};

// The status changes the server allows (C1, RequestStatusTransitions). Used only to offer valid choices:
// the server still checks every change, and its message is shown if the two lists ever differ.
export const NEXT_STATUSES: Record<RequestStatus, readonly RequestStatus[]> = {
  New: ['InProgress'],
  InProgress: ['Waiting', 'Completed'],
  Waiting: ['InProgress'],
  Completed: [],
};

export const PRIORITY_LABELS: Record<RequestPriority, string> = {
  Low: 'נמוכה',
  Medium: 'בינונית',
  High: 'גבוהה',
};

// A date input gives "yyyy-MM-dd" in the user's time zone. The API filters by exact UTC instants,
// inclusive on both ends, so a date range covers from the start of the first day to the end of the last.
export function startOfLocalDay(date: string): string {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(year, month - 1, day).toISOString();
}

export function endOfLocalDay(date: string): string {
  const [year, month, day] = date.split('-').map(Number);
  return new Date(new Date(year, month - 1, day + 1).getTime() - 1).toISOString();
}
