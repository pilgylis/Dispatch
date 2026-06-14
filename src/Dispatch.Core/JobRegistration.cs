namespace Dispatch.Core;

public sealed class JobRegistration(Type type)
{
    public Type JobType { get; } = type;
    public Type? ArgsType { get; init; }
    // When set, the Worker resolves this type instead of JobType (used to point at JobInvoker<TJob, TArgs>).
    public Type? InvokerType { get; init; }
}
