using PostsManagement.Application.Common;
using PostsManagement.Application.Features.Posts.DTOs;
using PostsManagement.Application.Interfaces;

namespace PostsManagement.Application.Features.Posts.Queries;

public sealed record GetPostByIdQuery(long Id);

public sealed class GetPostByIdQueryHandler(IPostRepository repository)
    : IQueryHandler<GetPostByIdQuery, PostDto?>
{
    public async Task<PostDto?> HandleAsync(GetPostByIdQuery query, CancellationToken cancellationToken)
    {
        var post = await repository.GetByIdAsync(query.Id, cancellationToken);
        return post?.ToDto();
    }
}
