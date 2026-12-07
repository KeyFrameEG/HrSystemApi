using BLL.Infrastructure.Settings;
using Helper.Exceptions;
using Microsoft.AspNetCore.Mvc.Filters;

namespace API.Filters
{
    /// <summary>The phase a controller or action belongs to; phase 1 needs no attribute (always on).</summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class PhaseAttribute : Attribute
    {
        public PhaseAttribute(int phase)
        {
            Phase = phase;
        }

        public int Phase { get; }
    }

    /// <summary>An endpoint of a phase that is off answers 404, as if it did not exist (UI/UX section 2).</summary>
    public class PhaseFilter : IAsyncResourceFilter
    {
        private readonly IHrSettings _settings;

        public PhaseFilter(IHrSettings settings)
        {
            _settings = settings;
        }

        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            var phase = context.ActionDescriptor.EndpointMetadata.OfType<PhaseAttribute>().LastOrDefault();
            if (phase != null && !await _settings.IsPhaseEnabledAsync(phase.Phase))
                throw new NotFoundException();

            await next();
        }
    }
}
