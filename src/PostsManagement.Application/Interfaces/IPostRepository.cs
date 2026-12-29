using PostsManagement.Domain.Entities;

namespace PostsManagement.Application.Interfaces;

public interface IPostRepository
{
    Task<int> CountAsync(PostFilter filter, CancellationToken cancellationToken);

    /// <summary>Rows ordered by CreatedAt DESC, Id DESC, using OFFSET/LIMIT.</summary>
    Task<IReadOnlyList<Post>> GetPostsAsync(
        PostFilter filter, int offset, int limit, CancellationToken cancellationToken);

    /// <summary>Read-only (untracked) lookup.</summary>
    Task<Post?> GetByIdAsync(long id, CancellationToken cancellationToken);

    /// <summary>Tracked lookup for update and delete.</summary>
    Task<Post?> GetForUpdateAsync(long id, CancellationToken cancellationToken);

    void Add(Post post);
    void Remove(Post post);

    /// <summary>
    /// False if the row being updated or deleted no longer exists.
    /// Throws ConcurrencyConflictException if it still exists but was changed.
    /// </summary>
    Task<bool> SaveChangesAsync(CancellationToken cancellationToken);
}
