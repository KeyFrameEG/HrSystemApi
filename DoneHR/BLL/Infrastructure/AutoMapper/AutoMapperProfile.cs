using AutoMapper;
using Helper.Mapping;

namespace BLL.Infrastructure.AutoMapper
{
    /// <summary>A view model that needs more than a same-name map writes its own maps here.</summary>
    public interface IHaveCustomMapping
    {
        void CreateMappings(IProfileExpression configuration);
    }

    /// <summary>
    /// Builds the maps of the BLL view models: a two-way map for each IMapFrom&lt;TEntity&gt;
    /// (the pattern of Done), then the maps of each IHaveCustomMapping.
    /// </summary>
    public class AutoMapperProfile : Profile
    {
        public AutoMapperProfile()
        {
            var types = typeof(AutoMapperProfile).Assembly.GetExportedTypes()
                .Where(t => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition)
                .ToList();

            foreach (var destination in types)
            {
                var sources = destination.GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMapFrom<>))
                    .Select(i => i.GetGenericArguments()[0]);
                foreach (var source in sources)
                    CreateMap(source, destination).ReverseMap();
            }

            foreach (var type in types.Where(t => typeof(IHaveCustomMapping).IsAssignableFrom(t)))
                ((IHaveCustomMapping)Activator.CreateInstance(type)!).CreateMappings(this);
        }
    }
}
