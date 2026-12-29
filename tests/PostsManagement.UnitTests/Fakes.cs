using PostsManagement.Application.Interfaces;
using PostsManagement.Domain.Entities;

namespace PostsManagement.UnitTests;

internal sealed class FakePostRepository(int count = 0) : IPostRepository
{
    public List<Post> Posts { get; } = [.. Enumerable.Range(1, count).Select(i =>
        new Post($"Title {i}", "Body", "Author", "Category", true, new DateTime(2026, 1, 1).AddMinutes(i)))];

    public int PageQueries { get; private set; }
    public int Saves { get; private set; }

    public PostFilter? LastFilter { get; private set; }

    public Task<int> CountAsync(PostFilter filter, CancellationToken cancellationToken)
    {
        LastFilter = filter;
        return Task.FromResult(Posts.Count);
    }

    public Task<IReadOnlyList<Post>> GetPostsAsync(
        PostFilter filter, int offset, int limit, CancellationToken cancellationToken)
    {
        PageQueries++;
        return Task.FromResult<IReadOnlyList<Post>>([.. Posts.Skip(offset).Take(limit)]);
    }

    // Ids are database generated, so the fake treats the 1-based position as the id.
    public Task<Post?> GetByIdAsync(long id, CancellationToken cancellationToken) =>
        Task.FromResult(id >= 1 && id <= Posts.Count ? Posts[(int)id - 1] : null);

    public Task<Post?> GetForUpdateAsync(long id, CancellationToken cancellationToken) =>
        GetByIdAsync(id, cancellationToken);

    public void Add(Post post) => Posts.Add(post);
    public void Remove(Post post) => Posts.Remove(post);

    public bool RowVanished { get; set; }

    public Task<bool> SaveChangesAsync(CancellationToken cancellationToken)
    {
        Saves++;
        return Task.FromResult(!RowVanished);
    }
}
