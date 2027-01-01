import { Signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { interval, map } from 'rxjs';

/** The current time in milliseconds, updated every second. Call it in a field of a component. */
export function clock(): Signal<number> {
  return toSignal(interval(1000).pipe(map(() => Date.now())), { initialValue: Date.now() });
}

/** `6 d 4 h 12 min`, and `04:12:09` on the last day. */
export function formatTimeLeft(endsAt: string, now: number): string {
  const seconds = Math.max(0, Math.floor((Date.parse(endsAt) - now) / 1000));
  const days = Math.floor(seconds / 86_400);
  const hours = Math.floor((seconds % 86_400) / 3600);
  const minutes = Math.floor((seconds % 3600) / 60);
  return days > 0
    ? `${days} d ${hours} h ${minutes} min`
    : [hours, minutes, seconds % 60].map((part) => String(part).padStart(2, '0')).join(':');
}
