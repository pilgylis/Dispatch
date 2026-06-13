import { Component, inject, signal } from '@angular/core';
import { toSignal, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { MatTabsModule } from '@angular/material/tabs';
import { MatTableModule } from '@angular/material/table';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { interval, skip, take } from 'rxjs';
import { AdminJobsService } from './admin-jobs.service';
import { JobExecutionDto } from './admin-jobs.models';
import { ErrorDetailDialogComponent } from './error-detail-dialog.component';

@Component({
  standalone: true,
  selector: 'app-job-list',
  templateUrl: './job-list.component.html',
  styleUrl: './job-list.component.scss',
  imports: [DatePipe, MatTabsModule, MatTableModule, MatChipsModule, MatProgressBarModule, MatIconModule, MatButtonModule]
})
export class JobListComponent {
  private readonly adminJobsService = inject(AdminJobsService);
  private readonly dialog = inject(MatDialog);

  runningJobs = toSignal(this.adminJobsService.runningJobs$, { initialValue: [] });
  completedJobs = toSignal(this.adminJobsService.completedJobs$, { initialValue: [] });
  failedJobs = toSignal(this.adminJobsService.failedJobs$, { initialValue: [] });

  isLoading = signal(true);

  protected readonly now = toSignal(interval(1000), { initialValue: -1 });

  constructor() {
    this.adminJobsService.runningJobs$.pipe(skip(1), take(1), takeUntilDestroyed())
      .subscribe(() => this.isLoading.set(false));
  }

  getElapsed(startedAt: string | null): string {
    if (!startedAt) return '0s';
    const seconds = Math.floor((new Date().getTime() - new Date(startedAt).getTime()) / 1000);
    return `${seconds}s`;
  }

  getDuration(startedAt: string | null, completedAt: string | null): string {
    if (!startedAt || !completedAt) return '—';
    const seconds = Math.floor((new Date(completedAt).getTime() - new Date(startedAt).getTime()) / 1000);
    return `${seconds}s`;
  }

  openErrorDialog(job: JobExecutionDto): void {
    this.dialog.open(ErrorDetailDialogComponent, {
      data: job,
      maxWidth: '600px',
      width: '90vw'
    });
  }
}
