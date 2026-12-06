using BLL.MangmentOpreation;
using Helper;
using Microsoft.Extensions.DependencyInjection;

namespace BLL.Infrastructure
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the BLL by convention: every class with an interface that inherits
        /// IScopedService as scoped behind that interface, every BLL_* class as scoped on its own,
        /// and the generic repository.
        /// </summary>
        public static IServiceCollection AddConventionalServices(this IServiceCollection services)
        {
            var classes = typeof(ServiceCollectionExtensions).Assembly.GetExportedTypes()
                .Where(t => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition);

            foreach (var implementation in classes)
            {
                var scopedInterfaces = implementation.GetInterfaces()
                    .Where(i => i != typeof(IScopedService) && typeof(IScopedService).IsAssignableFrom(i));
                foreach (var service in scopedInterfaces)
                    services.AddScoped(service, implementation);

                if (implementation.Name.StartsWith("BLL_", StringComparison.Ordinal))
                    services.AddScoped(implementation);
            }

            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            return services;
        }
    }
}
