namespace Dispatch.Core;

public sealed class JobRegistration(Type type)
{
    public Type JobType { get; } = type;
    public Type? ArgsType { get; init; }
}
