import { Component, inject, signal, viewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormGroup, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { toSignal } from '@angular/core/rxjs-interop';
import { AdminJobsService } from './admin-jobs.service';
import { JobSchema, SchedulePreset } from './admin-jobs.models';
import { ScheduleBuilderComponent } from './schedule-builder.component';
import { buildCronExpression } from './cron-builder.util';

@Component({
  standalone: true,
  selector: 'app-trigger-job-dialog',
  templateUrl: './trigger-job-dialog.component.html',
  styleUrl: './trigger-job-dialog.component.scss',
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatSelectModule,
    MatInputModule,
    MatCheckboxModule,
    MatButtonToggleModule,
    ScheduleBuilderComponent
  ]
})
export class TriggerJobDialogComponent {
  private readonly adminJobsService = inject(AdminJobsService);
  private readonly dialogRef = inject(MatDialogRef<TriggerJobDialogComponent>);
  private readonly snackBar = inject(MatSnackBar);

  readonly jobTypes = toSignal(this.adminJobsService.jobTypes$, { initialValue: [] });
  readonly jobSchemas = toSignal(this.adminJobsService.jobSchemas$, { initialValue: {} });
  readonly mode = signal<'immediate' | 'scheduled' | 'recurring'>('immediate');
  readonly selectedJobKey = signal<string>('');
  readonly scheduledAt = signal<string>('');
  readonly currentPreset = signal<SchedulePreset>({ type: 'every-n-minutes', n: 5 });
  readonly isSubmitting = signal(false);

  readonly argsFormGroup = signal<FormGroup | null>(null);
  readonly schemaFallback = signal(false);
  readonly schemaProperties = signal<Array<{ key: string; type: string; required: boolean }>>([]);

  readonly scheduleBuilder = viewChild(ScheduleBuilderComponent);

  onPresetChange(preset: SchedulePreset): void {
    this.currentPreset.set(preset);
  }

  onJobSelect(jobKey: string): void {
    this.selectedJobKey.set(jobKey);
    this.rebuildArgsForm(jobKey);
  }

  private rebuildArgsForm(jobKey: string): void {
    const schemas = this.adminJobsService.jobSchemas$.value;
    const schema = schemas[jobKey] as JobSchema | undefined;

    if (schema === undefined) {
      this.schemaFallback.set(true);
      this.schemaProperties.set([]);
      this.argsFormGroup.set(new FormGroup({ argsJson: new FormControl('') }));
      return;
    }

    this.schemaFallback.set(false);
    const props = schema.properties ?? {};
    const required = schema.required ?? [];
    const entries = Object.entries(props);

    if (entries.length === 0) {
      this.schemaProperties.set([]);
      this.argsFormGroup.set(null);
      return;
    }

    const controls: Record<string, FormControl> = {};
    const propList: Array<{ key: string; type: string; required: boolean }> = [];
    for (const [key, prop] of entries) {
      const isRequired = required.includes(key);
      controls[key] = new FormControl(null, isRequired ? [Validators.required] : []);
      propList.push({ key, type: prop.type ?? 'string', required: isRequired });
    }
    this.argsFormGroup.set(new FormGroup(controls));
    this.schemaProperties.set(propList);
  }

  private buildArgsJson(): string | null {
    const fg = this.argsFormGroup();
    if (!fg) return null;

    if (this.schemaFallback()) {
      const raw = fg.getRawValue()['argsJson'] as string;
      return raw?.trim() || null;
    }

    return JSON.stringify(fg.getRawValue());
  }

  async submit(): Promise<void> {
    const jobKey = this.selectedJobKey();
    if (!jobKey) return;

    const fg = this.argsFormGroup();
    if (fg && fg.invalid) return;

    const argsJson = this.buildArgsJson();
    this.isSubmitting.set(true);
    try {
      if (this.mode() === 'immediate') {
        await this.adminJobsService.triggerImmediate(jobKey, argsJson);
      } else if (this.mode() === 'scheduled') {
        await this.adminJobsService.triggerScheduled(jobKey, new Date(this.scheduledAt()), argsJson);
      } else {
        const builder = this.scheduleBuilder();
        const preset = builder ? builder.currentPreset() : this.currentPreset();
        const cron = buildCronExpression(preset);
        await this.adminJobsService.triggerRecurring(jobKey, cron, argsJson);
      }
      this.dialogRef.close(true);
    } catch (err: any) {
      const msg = err?.error?.errors?.[0]?.message ?? 'Failed to trigger job. Please try again.';
      this.snackBar.open(msg, 'Dismiss', { duration: 5000 });
    } finally {
      this.isSubmitting.set(false);
    }
  }

  cancel(): void {
    this.dialogRef.close(false);
  }
}
