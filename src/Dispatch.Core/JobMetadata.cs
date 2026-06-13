namespace Dispatch.Core;

public class JobMetadata
{
    public string Name { get; set; } = string.Empty;
    public string TypeName { get; set; } = string.Empty;
    public string? ArgsType { get; set; }
    public string? ArgsSchema { get; set; }
}
