namespace Dispatch.Core;

public interface IJobMetadataRegistry
{
    IEnumerable<Type> GetTypes();
    IEnumerable<JobMetadata> GetAllMetadata();
    JobMetadata? GetJobMetadata(string name);
}
