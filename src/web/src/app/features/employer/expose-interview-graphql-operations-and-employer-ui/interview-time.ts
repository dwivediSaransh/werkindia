const DAY_MS = 24 * 60 * 60 * 1000;

function wallClockFormatter(timeZone: string): Intl.DateTimeFormat {
  return new Intl.DateTimeFormat('en-GB', {
    timeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    hourCycle: 'h23',
  });
}

function wallClock(formatter: Intl.DateTimeFormat, instant: number): string {
  const fields = Object.fromEntries(
    formatter.formatToParts(instant).map(({ type, value }) => [type, value]),
  );
  return `${fields['year']}-${fields['month']}-${fields['day']}T${fields['hour']}:${fields['minute']}:${fields['second']}`;
}

export function storedInterviewTimeZone(value: string | null): string {
  if (!value) return 'UTC';
  try {
    wallClockFormatter(value);
    return value;
  } catch {
    return 'UTC';
  }
}

export function interviewFormTime(value: string, timeZone: string): string {
  const instant = Date.parse(value);
  return Number.isFinite(instant)
    ? wallClock(wallClockFormatter(timeZone), instant).slice(0, 16)
    : '';
}

export function interviewUtcTime(value: string, timeZone: string): string | null {
  if (!/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(value)) return null;
  const target = `${value}:00`;
  const wallClockAsUtc = Date.parse(`${target}Z`);
  if (!Number.isFinite(wallClockAsUtc)) return null;

  const formatter = wallClockFormatter(timeZone);
  const matches = new Set<number>();
  // Sample both sides of the date so a daylight-saving jump or overlap is detected.
  for (const sample of [wallClockAsUtc - DAY_MS, wallClockAsUtc, wallClockAsUtc + DAY_MS]) {
    const offset = Date.parse(`${wallClock(formatter, sample)}Z`) - sample;
    const instant = wallClockAsUtc - offset;
    if (wallClock(formatter, instant) === target) matches.add(instant);
  }
  if (matches.size !== 1) return null;
  const [instant] = matches;
  return new Date(instant).toISOString();
}
