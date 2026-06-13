namespace Dispatch.Core.Exceptions;

public class JobArgsValidationException(IReadOnlyList<JobArgsValidationError> errors)
    : Exception("Job args validation failed.")
{
    public IReadOnlyList<JobArgsValidationError> Errors { get; } = errors;
}
