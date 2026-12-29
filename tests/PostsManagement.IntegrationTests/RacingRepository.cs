using PostsManagement.Application.Interfaces;
using PostsManagement.Domain.Entities;

namespace PostsManagement.IntegrationTests;

/// <summary>Runs <paramref name="interfere"/> between a request's read and its save.</summary>
internal sealed class RacingRepository(IPostRepository inner, Func<long, Task> interfere) : IPostRepository
{
    public async Task<Post?> GetForUpdateAsync(long id, CancellationToken cancellationToken)
    {
        var post = await inner.GetForUpdateAsync(id, cancellationToken);
        await interfere(id);
        return post;
    }

    public Task<int> CountAsync(PostFilter filter, CancellationToken cancellationToken) =>
        inner.CountAsync(filter, cancellationToken);

    public Task<IReadOnlyList<Post>> GetPostsAsync(
        PostFilter filter, int offset, int limit, CancellationToken cancellationToken) =>
        inner.GetPostsAsync(filter, offset, limit, cancellationToken);

    public Task<Post?> GetByIdAsync(long id, CancellationToken cancellationToken) =>
        inner.GetByIdAsync(id, cancellationToken);

    public void Add(Post post) => inner.Add(post);
    public void Remove(Post post) => inner.Remove(post);
    public Task<bool> SaveChangesAsync(CancellationToken cancellationToken) => inner.SaveChangesAsync(cancellationToken);
}
