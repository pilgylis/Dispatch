using Dispatch.Core.Abstractions;

namespace Dispatch.Api.Features.Jobs;

public class HttpContextJobUserContext(IHttpContextAccessor httpContextAccessor) : IJobUserContext
{
    public string? GetCurrentUserName() => httpContextAccessor.HttpContext?.User?.Identity?.Name;
}
