using System.Reflection;
using Microsoft.Extensions.Logging;
using NJsonSchema;

namespace Dispatch.Core;

public class JobMetadataRegistry : IJobMetadataRegistry
{
    private readonly IReadOnlyList<JobMetadata> _cache;
    private readonly IReadOnlyList<Type> _types;

    public JobMetadataRegistry(IEnumerable<JobRegistration> registrations, ILogger<JobMetadataRegistry> logger)
        : this(registrations, logger, DefaultGenerateSchema) { }

    internal JobMetadataRegistry(IEnumerable<JobRegistration> registrations,
        ILogger<JobMetadataRegistry> logger, Func<Type?, ILogger, string?> schemaGenerator)
    {
        var regList = registrations.ToList();
        _types = regList.Select(r => r.JobType).ToList().AsReadOnly();
        _cache = BuildCache(regList, logger, schemaGenerator);
    }

    private static IReadOnlyList<JobMetadata> BuildCache(IEnumerable<JobRegistration> registrations,
        ILogger logger, Func<Type?, ILogger, string?> schemaGenerator)
    {
        var list = new List<JobMetadata>();
        foreach (var reg in registrations)
        {
            var attr = reg.JobType.GetCustomAttribute<JobAttribute>();
            if (attr is null)
            {
                logger.LogWarning("Job type {JobType} is missing [Job] attribute and will be skipped.", reg.JobType.Name);
                continue;
            }

            string? schema;
            try { schema = schemaGenerator(reg.ArgsType, logger); }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to generate JSON schema for {ArgsType}.", reg.ArgsType?.Name);
                schema = null;
            }

            var resolveType = reg.InvokerType ?? reg.JobType;
            list.Add(new JobMetadata
            {
                Name = attr.JobKey,
                TypeName = resolveType.AssemblyQualifiedName ?? resolveType.FullName ?? resolveType.Name,
                ArgsType = reg.ArgsType?.AssemblyQualifiedName,
                ArgsSchema = schema
            });
        }
        return list.AsReadOnly();
    }

    private static string? DefaultGenerateSchema(Type? argsType, ILogger logger)
    {
        if (argsType == null) return null;
        if (argsType == typeof(NoArgs)) return "{}";
        return JsonSchema.FromType(argsType).ToJson();
    }


    public IEnumerable<JobMetadata> GetAllMetadata() => _cache;
    public JobMetadata? GetJobMetadata(string name) =>
        _cache.FirstOrDefault(m => m.Name.Equals(name, StringComparison.Ordinal));
    public IEnumerable<Type> GetTypes() => _types;
}
