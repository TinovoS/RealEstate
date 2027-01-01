import { formatTimeLeft } from './auction-time';

const now = Date.parse('2027-01-01T12:00:00Z');

describe('formatTimeLeft', () => {
  it('shows days, hours and minutes when there is more than a day', () => {
    expect(formatTimeLeft('2027-01-07T16:12:30Z', now)).toBe('6 d 4 h 12 min');
  });

  it('counts seconds on the last day', () => {
    expect(formatTimeLeft('2027-01-01T16:02:09Z', now)).toBe('04:02:09');
  });

  it('stops at zero', () => {
    expect(formatTimeLeft('2027-01-01T11:59:00Z', now)).toBe('00:00:00');
  });
});
