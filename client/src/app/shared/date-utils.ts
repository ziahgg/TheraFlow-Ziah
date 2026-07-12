/**
 * The Api's Scheduling module treats every timestamp as literal UTC with no per-therapist
 * timezone concept (see `TheraFlow.Scheduling.Domain.AvailabilityChecker`: "there is no
 * per-therapist timezone concept in this portfolio scope, so callers are expected to express
 * availability in UTC"). To stay consistent with that, every function here works in UTC
 * components (`getUTCFullYear`, `setUTCHours`, `timeZone: 'UTC'` in Intl calls, etc.) rather than
 * the browser's local timezone — otherwise a form value like "10:00" would silently mean a
 * different wall-clock hour depending on which timezone the browser happens to be in, and could
 * come back rejected by availability validation that was applied to a different hour than the
 * one displayed. Every date/time this module touches should be read as "the clinic's own clock,"
 * not "the visitor's local clock."
 */

/** Monday of the UTC week containing `date`. */
export function startOfWeek(date: Date): Date {
  const result = new Date(date);
  const day = result.getUTCDay(); // 0 = Sunday
  const diffToMonday = day === 0 ? -6 : 1 - day;
  result.setUTCDate(result.getUTCDate() + diffToMonday);
  result.setUTCHours(0, 0, 0, 0);
  return result;
}

export function addDays(date: Date, days: number): Date {
  const result = new Date(date);
  result.setUTCDate(result.getUTCDate() + days);
  return result;
}

export function isSameDay(a: Date, b: Date): boolean {
  return (
    a.getUTCFullYear() === b.getUTCFullYear() &&
    a.getUTCMonth() === b.getUTCMonth() &&
    a.getUTCDate() === b.getUTCDate()
  );
}

export function formatDayHeader(date: Date): string {
  return date.toLocaleDateString(undefined, { weekday: 'short', month: 'short', day: 'numeric', timeZone: 'UTC' });
}

export function formatTime(isoString: string): string {
  return new Date(isoString).toLocaleTimeString(undefined, { hour: 'numeric', minute: '2-digit', timeZone: 'UTC' });
}

export function formatWeekRange(weekStart: Date): string {
  const weekEnd = addDays(weekStart, 6);
  // Always include the month on both ends — passing `month: undefined` to omit a repeated
  // month conditionally trips a formatting bug in some Intl implementations (renders literally
  // as "(day: N)" instead of falling back to just day/year), so always-show-month sidesteps it
  // and stays unambiguous besides.
  const startLabel = weekStart.toLocaleDateString(undefined, { month: 'short', day: 'numeric', timeZone: 'UTC' });
  const endLabel = weekEnd.toLocaleDateString(undefined, { month: 'short', day: 'numeric', year: 'numeric', timeZone: 'UTC' });
  return `${startLabel} – ${endLabel}`;
}

/** Combines a yyyy-MM-dd date input value with an HH:mm time input value into an ISO 8601 UTC
 * string — the two values as typed *are* the UTC wall-clock time, not a local time to convert.
 * Built directly (no `new Date(dateTimeString)` parse) specifically to avoid the browser's local
 * timezone being applied anywhere in this conversion. */
export function toIsoUtc(dateValue: string, timeValue: string): string {
  const [year, month, day] = dateValue.split('-').map(Number);
  const [hour, minute] = timeValue.split(':').map(Number);
  return new Date(Date.UTC(year, month - 1, day, hour, minute, 0)).toISOString();
}
