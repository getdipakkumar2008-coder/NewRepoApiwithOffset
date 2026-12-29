using Microsoft.OpenApi;
using PostsManagement.API.Middleware;

namespace PostsManagement.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Posts Management API", Version = "v1" });
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory,
                $"{typeof(ServiceCollectionExtensions).Assembly.GetName().Name}.xml"));
        });
        return services;
    }
}
