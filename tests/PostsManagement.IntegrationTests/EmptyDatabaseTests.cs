using System.Net.Http.Json;
using PostsManagement.Application.Common;
using PostsManagement.Application.Features.Posts.DTOs;

namespace PostsManagement.IntegrationTests;

public class EmptyDatabaseTests(PostsApiFixture fixture) : IClassFixture<PostsApiFixture>
{
    [Fact]
    public async Task Empty_table_returns_an_empty_page() // EC-02
    {
        var client = fixture.CreateClient();
        await fixture.ExecuteAsync("""TRUNCATE "Posts" """);

        var page = (await client.GetFromJsonAsync<PagedResponse<PostSummaryDto>>("/api/posts?offset=10"))!;

        Assert.Empty(page.Data);
        Assert.Equal(new PaginationMetadata(10, 10, 0, false, false), page.Pagination);
    }
}
