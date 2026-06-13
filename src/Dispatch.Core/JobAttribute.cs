namespace Dispatch.Core;

[AttributeUsage(AttributeTargets.Class)]
public class JobAttribute : Attribute
{
    public string JobKey { get; }

    public JobAttribute(string jobKey)
    {
        if (string.IsNullOrEmpty(jobKey))
            throw new ArgumentNullException(nameof(jobKey));
        JobKey = jobKey;
    }
}
