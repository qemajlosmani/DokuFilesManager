using Mapster;
using MapsterMapper;
using Microsoft.Extensions.DependencyInjection;

namespace DokuFilesManager.Application.Mappings;

public static class MapsterConfigRegistrar
{
    public static IServiceCollection AddMapsterConfig(this IServiceCollection services)
    {
        var config = TypeAdapterConfig.GlobalSettings;

        config.Scan(typeof(MapsterConfigRegistrar).Assembly);

        config.Compile();

        services.AddSingleton(config);
        services.AddScoped<IMapper>(sp => new Mapper(config));

        return services;
    }
}
