import { describe, expect, it } from 'vitest';
import {
  formatDate,
  formatDateTime,
  formatDateTimeSeconds,
  formatTime,
  formatTimeSeconds,
  formatUtcDateTimeFromUnixSeconds,
  formatUtcTimeFromUnixSeconds,
} from './datetime';

// Local-time formatters are exercised with Date instances constructed in
// local time, so expectations hold regardless of the test runner's TZ.
const localDate = new Date(2026, 6, 10, 21, 19, 5); // 2026-07-10 21:19:05 local

describe('datetime formatting', () => {
  it('formats dates as YYYY-MM-DD', () => {
    expect(formatDate(localDate)).toBe('2026-07-10');
  });

  it('formats times with a 24-hour clock', () => {
    expect(formatTime(localDate)).toBe('21:19');
    expect(formatTimeSeconds(localDate)).toBe('21:19:05');
  });

  it('formats date and time combined', () => {
    expect(formatDateTime(localDate)).toBe('2026-07-10 21:19');
    expect(formatDateTimeSeconds(localDate)).toBe('2026-07-10 21:19:05');
  });

  it('pads single-digit fields with zeros', () => {
    const earlyMorning = new Date(2026, 0, 2, 3, 4, 6);
    expect(formatDateTimeSeconds(earlyMorning)).toBe('2026-01-02 03:04:06');
  });

  it('accepts Date, ISO string, and epoch milliseconds', () => {
    const iso = localDate.toISOString();
    const epochMs = localDate.getTime();
    expect(formatDateTime(iso)).toBe(formatDateTime(localDate));
    expect(formatDateTime(epochMs)).toBe(formatDateTime(localDate));
  });

  it('formats meter clocks from Unix seconds in UTC', () => {
    // 2026-07-10 21:19:00 UTC
    expect(formatUtcDateTimeFromUnixSeconds(1783718340)).toBe('2026-07-10 21:19:00 UTC');
    expect(formatUtcTimeFromUnixSeconds(1783718340)).toBe('21:19 UTC');
  });
});
