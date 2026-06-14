using Dispatch.Core.Models;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Dispatch.QuartzProvider;

public class QuartzJobHelper(ILogger<QuartzJobHelper> logger) : IQuartzJobHelper
{
    public IJobDetail CreateJob(JobDefinition jobDefinition)
    {
        var jobKey = new JobKey(jobDefinition.Id!);
        var data = new JobDataMap { { "JobId", jobDefinition.Id! } };
        var detail = JobBuilder.Create<ScheduleExecutionJob>()
            .WithIdentity(jobKey)
            .SetJobData(data)
            .Build();
        logger.LogDebug("Job detail created for {JobId}", jobDefinition.Id);
        return detail;
    }

    public ITrigger? CreateTrigger(JobDefinition jobDefinition)
    {
        var builder = TriggerBuilder.Create().WithIdentity(jobDefinition.Id!);

        if (jobDefinition.RunAt.HasValue)
        {
            logger.LogInformation("Scheduling one-time job {JobId} at {RunAt}", jobDefinition.Id, jobDefinition.RunAt.Value);
            builder.StartAt(jobDefinition.RunAt.Value);
        }
        else if (!string.IsNullOrEmpty(jobDefinition.CronPattern))
        {
            var quartzCron = ToQuartzCron(jobDefinition.CronPattern);
            logger.LogInformation("Scheduling recurring job {JobId} with cron {Cron}", jobDefinition.Id, quartzCron);

            var schedule = CronScheduleBuilder.CronSchedule(quartzCron)
                .InTimeZone(TimeZoneInfo.Utc)
                .WithMisfireHandlingInstructionDoNothing();
            builder.WithSchedule(schedule);

            if (jobDefinition.RecurringStartDate.HasValue)
                builder.StartAt(jobDefinition.RecurringStartDate.Value);
            if (jobDefinition.RecurringEndDate.HasValue)
                builder.EndAt(jobDefinition.RecurringEndDate.Value.AddDays(1).AddSeconds(-1));
        }
        else
        {
            return null;
        }

        return builder.Build();
    }

    // Converts 5-field standard cron (mm hh dom mon dow) to 6-field Quartz cron (ss mm hh dom mon dow)
    private static string ToQuartzCron(string cron)
    {
        var parts = cron.Trim().Split(' ');
        if (parts.Length == 5)
        {
            var dow = parts[4] == "*" ? "?" : parts[4];
            return $"0 {parts[0]} {parts[1]} {parts[2]} {parts[3]} {dow}";
        }
        return cron;
    }
}
