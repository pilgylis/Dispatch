import { Component, OnInit, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AdminJobsService } from './admin-jobs.service';
import { TriggerJobDialogComponent } from './trigger-job-dialog.component';
import { WorkerHealthPanelComponent } from './worker-health-panel.component';
import { JobListComponent } from './job-list.component';

@Component({
  standalone: true,
  selector: 'app-jobs-dashboard',
  templateUrl: './jobs-dashboard.component.html',
  styleUrl: './jobs-dashboard.component.scss',
  imports: [
    WorkerHealthPanelComponent,
    JobListComponent,
    MatButtonModule,
    MatDialogModule,
    MatIconModule
  ]
})
export class JobsDashboardComponent implements OnInit {
  private readonly adminJobsService = inject(AdminJobsService);
  private readonly snackBar = inject(MatSnackBar);
  private readonly dialog = inject(MatDialog);

  workers = toSignal(this.adminJobsService.workerHealth$, { initialValue: [] });

  ngOnInit(): void {
    this.adminJobsService.init().catch(() => {
      this.snackBar.open('Failed to load jobs data. Please refresh.', 'Dismiss', { duration: 5000 });
    });
  }

  openTriggerDialog(): void {
    this.dialog.open(TriggerJobDialogComponent, {
      width: '500px',
      maxWidth: '95vw'
    });
  }
}
