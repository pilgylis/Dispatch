import { Component, computed, effect, output, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatRadioModule } from '@angular/material/radio';
import { MatSelectModule } from '@angular/material/select';
import { SchedulePreset } from './admin-jobs.models';
import { buildScheduleSummary } from './cron-builder.util';

@Component({
  standalone: true,
  selector: 'app-schedule-builder',
  templateUrl: './schedule-builder.component.html',
  styleUrl: './schedule-builder.component.scss',
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatFormFieldModule,
    MatSelectModule,
    MatInputModule,
    MatButtonToggleModule,
    MatRadioModule
  ]
})
export class ScheduleBuilderComponent {
  presetChange = output<SchedulePreset>();

  readonly presetType = signal<SchedulePreset['type']>('every-n-minutes');
  readonly n = signal(5);
  readonly hour = signal(9);
  readonly minute = signal(0);
  readonly selectedDays = signal<number[]>([1, 2, 3, 4, 5]);

  readonly currentPreset = computed<SchedulePreset>(() => {
    switch (this.presetType()) {
      case 'every-n-minutes': return { type: 'every-n-minutes', n: this.n() };
      case 'every-n-hours':   return { type: 'every-n-hours', n: this.n() };
      case 'every-n-days':    return { type: 'every-n-days', n: this.n() };
      case 'daily-at-time':   return { type: 'daily-at-time', hour: this.hour(), minute: this.minute() };
      case 'weekly-on-days':  return { type: 'weekly-on-days', days: this.selectedDays(), hour: this.hour(), minute: this.minute() };
    }
  });

  readonly summary = computed(() => buildScheduleSummary(this.currentPreset()));

  readonly dayOptions = [
    { value: 0, label: 'Sun' },
    { value: 1, label: 'Mon' },
    { value: 2, label: 'Tue' },
    { value: 3, label: 'Wed' },
    { value: 4, label: 'Thu' },
    { value: 5, label: 'Fri' },
    { value: 6, label: 'Sat' }
  ];

  constructor() {
    effect(() => {
      this.presetChange.emit(this.currentPreset());
    });
  }

  onNChange(value: string): void {
    const parsed = parseInt(value, 10);
    if (!isNaN(parsed) && parsed > 0) this.n.set(parsed);
  }

  onHourChange(value: string): void {
    const parsed = parseInt(value, 10);
    if (!isNaN(parsed) && parsed >= 0 && parsed <= 23) this.hour.set(parsed);
  }

  onMinuteChange(value: string): void {
    const parsed = parseInt(value, 10);
    if (!isNaN(parsed) && parsed >= 0 && parsed <= 59) this.minute.set(parsed);
  }

  isDaySelected(day: number): boolean {
    return this.selectedDays().includes(day);
  }

  toggleDay(day: number): void {
    const current = this.selectedDays();
    if (current.includes(day)) {
      const updated = current.filter(d => d !== day);
      if (updated.length > 0) this.selectedDays.set(updated);
    } else {
      this.selectedDays.set([...current, day].sort((a, b) => a - b));
    }
  }
}
