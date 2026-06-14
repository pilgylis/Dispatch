import { HttpClient } from '@angular/common/http';
import { Injectable, OnDestroy, inject } from '@angular/core';
import { BehaviorSubject, Subject, forkJoin, firstValueFrom, interval, of } from 'rxjs';
import { catchError, startWith, switchMap, takeUntil } from 'rxjs/operators';
import { JobExecutionDto, JobTypeDto, WorkerHealthEvent } from './admin-jobs.models';

@Injectable()
export class AdminJobsService implements OnDestroy {
  private readonly http = inject(HttpClient);
  private readonly destroy$ = new Subject<void>();

  readonly runningJobs$ = new BehaviorSubject<JobExecutionDto[]>([]);
  readonly completedJobs$ = new BehaviorSubject<JobExecutionDto[]>([]);
  readonly failedJobs$ = new BehaviorSubject<JobExecutionDto[]>([]);
  readonly workerHealth$ = new BehaviorSubject<WorkerHealthEvent[]>([]);
  readonly jobTypes$ = new BehaviorSubject<JobTypeDto[]>([]);
  readonly jobSchemas$ = new BehaviorSubject<Record<string, object>>({});

  async init(): Promise<void> {
    const [types, schemas] = await Promise.all([
      firstValueFrom(this.http.get<JobTypeDto[]>('/api/jobs').pipe(catchError(() => of([])))),
      firstValueFrom(this.http.get<Record<string, object>>('/api/jobs/schemas').pipe(catchError(() => of({}))))
    ]);
    this.jobTypes$.next(types ?? []);
    this.jobSchemas$.next(schemas ?? {});

    this.startPolling();
  }

  private startPolling(): void {
    interval(5000).pipe(
      startWith(0),
      switchMap(() => forkJoin({
        running: this.http.get<JobExecutionDto[]>('/api/jobs/executions?status=running').pipe(catchError(() => of([]))),
        completed: this.http.get<JobExecutionDto[]>('/api/jobs/executions?status=completed').pipe(catchError(() => of([]))),
        failed: this.http.get<JobExecutionDto[]>('/api/jobs/executions?status=failed').pipe(catchError(() => of([]))),
        workers: this.http.get<WorkerHealthEvent[]>('/api/jobs/workers').pipe(catchError(() => of([])))
      })),
      takeUntil(this.destroy$)
    ).subscribe(({ running, completed, failed, workers }) => {
      this.runningJobs$.next(running ?? []);
      this.completedJobs$.next(completed ?? []);
      this.failedJobs$.next(failed ?? []);
      this.workerHealth$.next(workers ?? []);
    });
  }

  triggerImmediate(jobKey: string, argsJson?: string | null): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>('/api/jobs', { jobKey, argsJson }));
  }

  triggerScheduled(jobKey: string, scheduledAt: Date, argsJson?: string | null): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>('/api/jobs/scheduled', {
      jobKey,
      scheduledAt: scheduledAt.toISOString(),
      argsJson
    }));
  }

  triggerRecurring(jobKey: string, cronExpression: string, argsJson?: string | null): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>('/api/jobs/recurring', { jobKey, cronExpression, argsJson }));
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
