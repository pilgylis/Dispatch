using Dispatch.Core.Models;
using Quartz;

namespace Dispatch.QuartzProvider;

public interface IQuartzJobHelper
{
    IJobDetail CreateJob(JobDefinition jobDefinition);
    ITrigger? CreateTrigger(JobDefinition jobDefinition);
}
