export interface JobExecutionDto {
  jobId: string;
  jobKey: string;
  status: string;
  startedAt: string | null;
  completedAt: string | null;
  errorMessage: string | null;
  errorDetails: string | null;
  triggeredBy: string | null;
  triggerSource: string | null;
}

export interface JobTypeDto {
  name: string;
  typeName: string;
}

export interface WorkerHealthEvent {
  workerId: string;
  isRunning: boolean;
  lastExecution: string | null;
  lastMessageReceived: string | null;
  timestamp: string;
  serviceType: string | null;
}

export type SchedulePreset =
  | { type: 'every-n-minutes'; n: number }
  | { type: 'every-n-hours'; n: number }
  | { type: 'every-n-days'; n: number }
  | { type: 'daily-at-time'; hour: number; minute: number }
  | { type: 'weekly-on-days'; days: number[]; hour: number; minute: number };

export interface JobSchemaProperty {
  type?: 'string' | 'integer' | 'number' | 'boolean';
  description?: string;
  minimum?: number;
  maximum?: number;
}

export interface JobSchema {
  type?: string;
  properties?: Record<string, JobSchemaProperty>;
  required?: string[];
  additionalProperties?: boolean;
}
