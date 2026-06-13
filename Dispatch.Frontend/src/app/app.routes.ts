import { Routes } from '@angular/router';
import { JobsDashboardComponent } from './jobs/jobs-dashboard.component';
import { AdminJobsService } from './jobs/admin-jobs.service';

export const routes: Routes = [
  { path: '', component: JobsDashboardComponent, providers: [AdminJobsService] },
  { path: '**', redirectTo: '' }
];
