import { SchedulePreset } from './admin-jobs.models';

export function buildCronExpression(preset: SchedulePreset): string {
  switch (preset.type) {
    case 'every-n-minutes': return `*/${preset.n} * * * *`;
    case 'every-n-hours':   return `0 */${preset.n} * * *`;
    case 'every-n-days':    return `0 0 */${preset.n} * *`;
    case 'daily-at-time':   return `${preset.minute} ${preset.hour} * * *`;
    case 'weekly-on-days':  return `${preset.minute} ${preset.hour} * * ${preset.days.join(',')}`;
  }
}

const DAY_NAMES = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

export function buildScheduleSummary(preset: SchedulePreset): string {
  switch (preset.type) {
    case 'every-n-minutes': return `Every ${preset.n} minute${preset.n === 1 ? '' : 's'}`;
    case 'every-n-hours':   return `Every ${preset.n} hour${preset.n === 1 ? '' : 's'}`;
    case 'every-n-days':    return `Every ${preset.n} day${preset.n === 1 ? '' : 's'}`;
    case 'daily-at-time':   return `Daily at ${formatTime(preset.hour, preset.minute)}`;
    case 'weekly-on-days':  return `Every ${preset.days.map(d => DAY_NAMES[d]).join(', ')} at ${formatTime(preset.hour, preset.minute)}`;
  }
}

function formatTime(hour: number, minute: number): string {
  const period = hour < 12 ? 'AM' : 'PM';
  const h = hour === 0 ? 12 : hour > 12 ? hour - 12 : hour;
  const m = minute.toString().padStart(2, '0');
  return `${h}:${m} ${period}`;
}
