using FluentValidation;
using Microsoft.Extensions.Logging;
using PostsManagement.Application.Common;
using PostsManagement.Application.Features.Posts.DTOs;
using PostsManagement.Application.Interfaces;

namespace PostsManagement.Application.Features.Posts.Commands;

public sealed record UpdatePostCommand(long Id, PostWriteDto Post);

/// <summary>Returns null when the post does not exist.</summary>
public sealed class UpdatePostCommandHandler(
    IPostRepository repository,
    IValidator<PostWriteDto> validator,
    TimeProvider clock,
    ILogger<UpdatePostCommandHandler> logger)
    : ICommandHandler<UpdatePostCommand, PostDto?>
{
    public async Task<PostDto?> HandleAsync(UpdatePostCommand command, CancellationToken cancellationToken)
    {
        var input = command.Post;
        await validator.ValidateAndThrowAsync(input, cancellationToken);

        var post = await repository.GetForUpdateAsync(command.Id, cancellationToken);
        if (post is null) return null;

        post.Update(input.Title!, input.Body!, input.Author!, input.Category!,
            input.IsPublished, clock.GetUtcNow().UtcDateTime);
        if (!await repository.SaveChangesAsync(cancellationToken)) return null;

        logger.LogInformation("Updated post {PostId}", post.Id);
        return post.ToDto();
    }
}
