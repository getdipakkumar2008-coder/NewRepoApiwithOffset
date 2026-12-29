using FluentValidation;
using PostsManagement.Application.Common;
using PostsManagement.Application.Features.Posts.Queries;
using PostsManagement.Application.Interfaces;

namespace PostsManagement.UnitTests;

public class PaginationTests
{
    [Theory]
    [InlineData(0, 10, 500, true, false)]
    [InlineData(10, 10, 500, true, true)]
    [InlineData(490, 10, 500, false, true)]
    [InlineData(500, 0, 500, false, true)]
    [InlineData(0, 0, 0, false, false)]
    [InlineData(10, 0, 0, false, false)]
    [InlineData(int.MaxValue, 0, 500, false, true)]
    public void Flags_follow_FR05(int offset, int count, int total, bool next, bool previous)
    {
        var page = PagedResponse<int>.Create(new int[count], offset, 10, total).Pagination;

        Assert.Equal((next, previous), (page.HasNextPage, page.HasPreviousPage));
    }

    [Fact]
    public void Query_defaults_are_offset_0_limit_10() =>
        Assert.Equal((0, 10), (new GetPostsQuery().Offset, new GetPostsQuery().Limit));

    [Theory]
    [InlineData(-1, 10, "offset")]
    [InlineData(0, 0, "limit")]
    [InlineData(0, -5, "limit")]
    [InlineData(0, 101, "limit")]
    public async Task Invalid_parameters_are_rejected_before_any_database_call(int offset, int limit, string field)
    {
        var repository = new FakePostRepository(5);
        var handler = new GetPostsQueryHandler(repository, new GetPostsQueryValidator());

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => handler.HandleAsync(new GetPostsQuery(offset, limit), CancellationToken.None));

        Assert.Equal(field, Assert.Single(error.Errors).PropertyName);
        Assert.Equal(0, repository.PageQueries);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(" Science ", "Science")]
    public async Task Category_is_trimmed_and_blank_means_no_filter(string? input, string? expected)
    {
        var repository = new FakePostRepository(1);
        var handler = new GetPostsQueryHandler(repository, new GetPostsQueryValidator());

        await handler.HandleAsync(new GetPostsQuery(Category: input, IsPublished: false), CancellationToken.None);

        Assert.Equal(new PostFilter(expected, false), repository.LastFilter);
    }

    [Theory]
    [InlineData(101, 'a')]
    [InlineData(1, '\0')]
    public async Task Invalid_category_is_rejected(int length, char character)
    {
        var handler = new GetPostsQueryHandler(new FakePostRepository(), new GetPostsQueryValidator());

        var error = await Assert.ThrowsAsync<ValidationException>(() => handler.HandleAsync(
            new GetPostsQuery(Category: new string(character, length)), CancellationToken.None));

        Assert.Equal("category", Assert.Single(error.Errors).PropertyName);
    }

    [Theory]
    [InlineData(0, 100, 25, 1)]
    [InlineData(25, 10, 0, 0)] // past the end: no second query
    public async Task Handler_returns_the_page(int offset, int limit, int expected, int queries)
    {
        var repository = new FakePostRepository(25);
        var handler = new GetPostsQueryHandler(repository, new GetPostsQueryValidator());

        var page = await handler.HandleAsync(new GetPostsQuery(offset, limit), CancellationToken.None);

        Assert.Equal(expected, page.Data.Count);
        Assert.Equal(25, page.Pagination.TotalRecords);
        Assert.Equal(queries, repository.PageQueries);
    }
}
