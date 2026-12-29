using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using PostsManagement.Application.Common;
using PostsManagement.Application.Features.Posts.Commands;
using PostsManagement.Application.Features.Posts.DTOs;
using PostsManagement.Application.Features.Posts.Queries;

namespace PostsManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<GetPostsQueryValidator>();
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<IQueryHandler<GetPostsQuery, PagedResponse<PostSummaryDto>>, GetPostsQueryHandler>();
        services.AddScoped<IQueryHandler<GetPostByIdQuery, PostDto?>, GetPostByIdQueryHandler>();
        services.AddScoped<ICommandHandler<CreatePostCommand, PostDto>, CreatePostCommandHandler>();
        services.AddScoped<ICommandHandler<UpdatePostCommand, PostDto?>, UpdatePostCommandHandler>();
        services.AddScoped<ICommandHandler<DeletePostCommand, bool>, DeletePostCommandHandler>();
        return services;
    }
}
