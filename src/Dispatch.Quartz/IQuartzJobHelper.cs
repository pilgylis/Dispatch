using Dispatch.Core.Models;
using Quartz;

namespace Dispatch.Quartz;

public interface IQuartzJobHelper
{
    IJobDetail CreateJob(JobDefinition jobDefinition);
    ITrigger? CreateTrigger(JobDefinition jobDefinition);
}
