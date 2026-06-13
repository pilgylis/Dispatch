namespace Dispatch.BackgroundJobBase;

public class SubscriptionOptions
{
    public string JobName { get; set; } = "Generic Job";
    public string Topic { get; set; } = string.Empty;
    public string? InstanceName { get; set; }
}
