using FluentValidation;
using PostsManagement.Application.Common;
using PostsManagement.Application.Features.Posts.DTOs;
using PostsManagement.Application.Interfaces;
using PostsManagement.Domain.Entities;

namespace PostsManagement.Application.Features.Posts.Queries;

public sealed record GetPostsQuery(
    int Offset = PaginationDefaults.Offset,
    int Limit = PaginationDefaults.Limit,
    string? Category = null,
    bool? IsPublished = null);

public sealed class GetPostsQueryValidator : AbstractValidator<GetPostsQuery>
{
    public GetPostsQueryValidator()
    {
        RuleFor(q => q.Offset).GreaterThanOrEqualTo(0).OverridePropertyName("offset");
        RuleFor(q => q.Limit).InclusiveBetween(1, PaginationDefaults.MaxLimit).OverridePropertyName("limit");
        RuleFor(q => q.Category)
            .Must(c => c is null || c.Trim().Length <= Post.CategoryMaxLength)
            .WithMessage($"'category' must be at most {Post.CategoryMaxLength} characters.")
            .Must(c => c is null || !c.Contains('\0'))
            .WithMessage("'category' must not contain the NUL character.")
            .OverridePropertyName("category");
    }
}

public sealed class GetPostsQueryHandler(IPostRepository repository, IValidator<GetPostsQuery> validator)
    : IQueryHandler<GetPostsQuery, PagedResponse<PostSummaryDto>>
{
    public async Task<PagedResponse<PostSummaryDto>> HandleAsync(GetPostsQuery query, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(query, cancellationToken);

        // Sequential on purpose: one DbContext cannot run two commands at once.
        var category = string.IsNullOrWhiteSpace(query.Category) ? null : query.Category.Trim();
        var filter = new PostFilter(category, query.IsPublished);

        var total = await repository.CountAsync(filter, cancellationToken);

        // Past the end there is nothing to fetch, so skip the second round trip.
        var posts = query.Offset < total
            ? await repository.GetPostsAsync(filter, query.Offset, query.Limit, cancellationToken)
            : [];

        return PagedResponse<PostSummaryDto>.Create(
            [.. posts.Select(p => p.ToSummary())], query.Offset, query.Limit, total);
    }
}
