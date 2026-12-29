using Microsoft.Extensions.Logging;
using PostsManagement.Application.Common;
using PostsManagement.Application.Interfaces;

namespace PostsManagement.Application.Features.Posts.Commands;

public sealed record DeletePostCommand(long Id);

/// <summary>Returns false when the post does not exist.</summary>
public sealed class DeletePostCommandHandler(IPostRepository repository, ILogger<DeletePostCommandHandler> logger)
    : ICommandHandler<DeletePostCommand, bool>
{
    public async Task<bool> HandleAsync(DeletePostCommand command, CancellationToken cancellationToken)
    {
        var post = await repository.GetForUpdateAsync(command.Id, cancellationToken);
        if (post is null) return false;

        repository.Remove(post);
        if (!await repository.SaveChangesAsync(cancellationToken)) return false;

        logger.LogInformation("Deleted post {PostId}", post.Id);
        return true;
    }
}
