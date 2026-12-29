using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PostsManagement.Application.Interfaces;
using PostsManagement.Infrastructure.Persistence;
using PostsManagement.Infrastructure.Repositories;

namespace PostsManagement.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "PostsManagementDb";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // Resolved on first use, so test hosts can override configuration.
        services.AddDbContext<AppDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>()
                .GetConnectionString(ConnectionStringName);

            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException(
                    $"Set the ConnectionStrings__{ConnectionStringName} environment variable.");

            options.UseNpgsql(connectionString);
        });

        services.AddScoped<IPostRepository, PostRepository>();
        return services;
    }
}
