namespace Dispatch.BackgroundJobBase;

public class BellightWorkerException : Exception
{
    public BellightWorkerException() { }
    public BellightWorkerException(string message) : base(message) { }
    public BellightWorkerException(string message, Exception innerException) : base(message, innerException) { }
}
