/**
 * Shared date/time formatting.
 *
 * All dates in the app use the fixed format YYYY-MM-DD with a 24-hour
 * clock, independent of the browser locale.
 */

type DateInput = Date | string | number;

function toDate(value: DateInput): Date {
  return value instanceof Date ? value : new Date(value);
}

function pad(value: number): string {
  return String(value).padStart(2, '0');
}

/** YYYY-MM-DD */
export function formatDate(value: DateInput): string {
  const d = toDate(value);
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

/** HH:mm (24-hour) */
export function formatTime(value: DateInput): string {
  const d = toDate(value);
  return `${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

/** HH:mm:ss (24-hour) */
export function formatTimeSeconds(value: DateInput): string {
  const d = toDate(value);
  return `${formatTime(d)}:${pad(d.getSeconds())}`;
}

/** YYYY-MM-DD HH:mm */
export function formatDateTime(value: DateInput): string {
  const d = toDate(value);
  return `${formatDate(d)} ${formatTime(d)}`;
}

/** YYYY-MM-DD HH:mm:ss */
export function formatDateTimeSeconds(value: DateInput): string {
  const d = toDate(value);
  return `${formatDate(d)} ${formatTimeSeconds(d)}`;
}

/** YYYY-MM-DD HH:mm:ss UTC — for meter clocks reported as Unix seconds */
export function formatUtcDateTimeFromUnixSeconds(seconds: number): string {
  const d = new Date(seconds * 1000);
  return `${d.getUTCFullYear()}-${pad(d.getUTCMonth() + 1)}-${pad(d.getUTCDate())} `
    + `${pad(d.getUTCHours())}:${pad(d.getUTCMinutes())}:${pad(d.getUTCSeconds())} UTC`;
}

/** HH:mm UTC — for meter clocks reported as Unix seconds */
export function formatUtcTimeFromUnixSeconds(seconds: number): string {
  const d = new Date(seconds * 1000);
  return `${pad(d.getUTCHours())}:${pad(d.getUTCMinutes())} UTC`;
}
