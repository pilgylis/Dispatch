import { Component, input } from '@angular/core';
import { NgClass, DatePipe, TitleCasePipe } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { WorkerHealthEvent } from './admin-jobs.models';

@Component({
  standalone: true,
  selector: 'app-worker-health-panel',
  templateUrl: './worker-health-panel.component.html',
  styleUrl: './worker-health-panel.component.scss',
  imports: [MatCardModule, MatIconModule, NgClass, DatePipe, TitleCasePipe]
})
export class WorkerHealthPanelComponent {
  workers = input.required<WorkerHealthEvent[]>();

  isStale(timestamp: string): boolean {
    return Date.now() - new Date(timestamp).getTime() >= 30000;
  }
}
