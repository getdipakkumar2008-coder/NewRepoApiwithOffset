using FluentValidation;
using Microsoft.Extensions.Logging;
using PostsManagement.Application.Common;
using PostsManagement.Application.Features.Posts.DTOs;
using PostsManagement.Application.Interfaces;
using PostsManagement.Domain.Entities;

namespace PostsManagement.Application.Features.Posts.Commands;

public sealed record CreatePostCommand(PostWriteDto Post);

public sealed class CreatePostCommandHandler(
    IPostRepository repository,
    IValidator<PostWriteDto> validator,
    TimeProvider clock,
    ILogger<CreatePostCommandHandler> logger)
    : ICommandHandler<CreatePostCommand, PostDto>
{
    public async Task<PostDto> HandleAsync(CreatePostCommand command, CancellationToken cancellationToken)
    {
        var input = command.Post;
        await validator.ValidateAndThrowAsync(input, cancellationToken);

        var post = new Post(input.Title!, input.Body!, input.Author!, input.Category!,
            input.IsPublished, clock.GetUtcNow().UtcDateTime);
        repository.Add(post);
        await repository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Created post {PostId}", post.Id);
        return post.ToDto();
    }
}
