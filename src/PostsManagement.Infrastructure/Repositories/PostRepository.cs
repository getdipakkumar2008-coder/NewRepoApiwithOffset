using Microsoft.EntityFrameworkCore;
using PostsManagement.Application.Common;
using PostsManagement.Application.Interfaces;
using PostsManagement.Domain.Entities;
using PostsManagement.Infrastructure.Persistence;

namespace PostsManagement.Infrastructure.Repositories;

public sealed class PostRepository(AppDbContext context) : IPostRepository
{
    public Task<int> CountAsync(PostFilter filter, CancellationToken cancellationToken) =>
        Filtered(filter).CountAsync(cancellationToken);

    public async Task<IReadOnlyList<Post>> GetPostsAsync(
        PostFilter filter, int offset, int limit, CancellationToken cancellationToken) =>
        await Filtered(filter)
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

    private IQueryable<Post> Filtered(PostFilter filter)
    {
        IQueryable<Post> posts = context.Posts;

        if (filter.Category is { } category)
            posts = posts.Where(p => p.Category == category);

        // Two literal predicates, not one parameter, so the planner can match the partial index.
        return filter.IsPublished switch
        {
            true => posts.Where(p => p.IsPublished),
            false => posts.Where(p => !p.IsPublished),
            null => posts,
        };
    }

    public Task<Post?> GetByIdAsync(long id, CancellationToken cancellationToken) =>
        context.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Post?> GetForUpdateAsync(long id, CancellationToken cancellationToken) =>
        context.Posts.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public void Add(Post post) => context.Posts.Add(post);

    public void Remove(Post post) => context.Posts.Remove(post);

    public async Task<bool> SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // No current values means the row is gone: that is "not found", not a conflict.
            if (await ex.Entries.Single().GetDatabaseValuesAsync(cancellationToken) is null)
                return false;

            // Translated so that upper layers need no EF Core types.
            throw new ConcurrencyConflictException(ex);
        }
    }
}
