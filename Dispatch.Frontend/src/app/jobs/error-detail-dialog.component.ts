import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { JobExecutionDto } from './admin-jobs.models';

@Component({
  standalone: true,
  selector: 'app-error-detail-dialog',
  templateUrl: './error-detail-dialog.component.html',
  styleUrl: './error-detail-dialog.component.scss',
  imports: [MatDialogModule, MatButtonModule]
})
export class ErrorDetailDialogComponent {
  readonly data = inject<JobExecutionDto>(MAT_DIALOG_DATA);
}
