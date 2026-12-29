using System.Net;
using System.Net.Http.Json;
using PostsManagement.Application.Common;
using PostsManagement.Application.Features.Posts.DTOs;

namespace PostsManagement.IntegrationTests;

/// <summary>Read-only tests over the 500 seeded rows.</summary>
public class PaginationApiTests(PostsApiFixture fixture) : IClassFixture<PostsApiFixture>
{
    private readonly HttpClient _client = fixture.CreateClient();

    private async Task<PagedResponse<PostSummaryDto>> Page(string query) =>
        (await _client.GetFromJsonAsync<PagedResponse<PostSummaryDto>>("/api/posts" + query))!;

    [Theory]
    [InlineData("", 10, 0, 10, true, false)]                                    // defaults
    [InlineData("?offset=0&limit=10", 10, 0, 10, true, false)]                  // AC-1
    [InlineData("?offset=10&limit=10", 10, 10, 10, true, true)]                 // AC-2
    [InlineData("?offset=20&limit=10", 10, 20, 10, true, true)]
    [InlineData("?offset=490&limit=10", 10, 490, 10, false, true)]              // AC-3
    [InlineData("?offset=500&limit=10", 0, 500, 10, false, true)]               // AC-4, EC-01
    [InlineData("?offset=495&limit=10", 5, 495, 10, false, true)]               // partial page
    [InlineData("?offset=0&limit=50", 50, 0, 50, true, false)]
    [InlineData("?offset=0&limit=100", 100, 0, 100, true, false)]               // EC-06
    [InlineData("?offset=2147483647&limit=100", 0, int.MaxValue, 100, false, true)] // EC-04
    public async Task Returns_the_requested_page(string query, int count, int offset, int limit, bool next, bool previous)
    {
        var page = await Page(query);

        Assert.Equal(count, page.Data.Count);
        Assert.Equal(new PaginationMetadata(offset, limit, 500, next, previous), page.Pagination);
    }

    [Theory]
    [InlineData("offset=-1&limit=10")]        // AC-5
    [InlineData("offset=0&limit=0")]          // AC-6
    [InlineData("offset=0&limit=500")]        // AC-7
    [InlineData("offset=0&limit=101")]        // EC-06
    [InlineData("offset=abc")]                // EC-05
    [InlineData("limit=1.5")]
    [InlineData("offset=2147483648")]
    [InlineData("isPublished=yes")]           // FR-13
    [InlineData("category=a%00b")]            // FR-12
    public async Task Invalid_parameters_return_problem_details(string query)
    {
        var response = await _client.GetAsync("/api/posts?" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task First_three_pages_match_one_large_page() // AC-8
    {
        var ids = new List<long>();
        foreach (var offset in new[] { 0, 10, 20 })
        {
            var page = await Page($"?offset={offset}&limit=10");
            Assert.Equal(10, page.Data.Count);
            ids.AddRange(page.Data.Select(p => p.Id));
        }

        Assert.Equal(30, ids.Distinct().Count());
        Assert.Equal((await Page("?limit=30")).Data.Select(p => p.Id), ids);
    }

    [Fact]
    public async Task Walking_every_page_visits_each_post_once_in_order() // FR-03, EC-03
    {
        var all = new List<PostSummaryDto>();
        for (var offset = 0; offset < 500; offset += 7) // odd size splits tied timestamps
            all.AddRange((await Page($"?offset={offset}&limit=7")).Data);

        Assert.Equal(500, all.Select(p => p.Id).Distinct().Count());
        Assert.True(all.GroupBy(p => p.CreatedAt).Any(g => g.Count() > 1), "seed must contain ties");
        Assert.Equal(all.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id), all);
    }

    [Theory]
    [InlineData("category=Science", 59, "Science", null)]                        // AC-9
    [InlineData("isPublished=true", 397, null, true)]                            // AC-10
    [InlineData("isPublished=false", 103, null, false)]
    [InlineData("category=Science&isPublished=true", 54, "Science", true)]
    [InlineData("category=Science&isPublished=false", 5, "Science", false)]      // AC-11
    [InlineData("category=%20Science%20", 59, "Science", null)]                  // FR-12
    [InlineData("category=&isPublished=", 500, null, null)]
    [InlineData("isPublished=TRUE", 397, null, true)]                            // FR-13
    [InlineData("isPublished=false&isPublished=abc", 103, null, false)]          // FR-13
    public async Task Filtered_pages_cover_exactly_the_matching_posts(
        string filter, int total, string? category, bool? published)
    {
        var all = new List<PostSummaryDto>();
        for (var offset = 0; offset < total; offset += 7)
        {
            var page = await Page($"?{filter}&offset={offset}&limit=7");
            Assert.Equal(
                new PaginationMetadata(offset, 7, total, offset + 7 < total, offset > 0), page.Pagination);
            all.AddRange(page.Data);
        }

        Assert.Equal(total, all.Select(p => p.Id).Distinct().Count());
        Assert.All(all, p => Assert.True(category is null || p.Category == category));
        Assert.All(all, p => Assert.True(published is null || p.IsPublished == published));
        Assert.Equal(all.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id), all);
    }

    [Theory]
    [InlineData("category=Nope")]
    [InlineData("category=science")]
    [InlineData("category=Science%27%20OR%201%3D1--")]
    public async Task Filter_without_matches_returns_an_empty_page(string filter) // EC-10
    {
        var page = await Page("?" + filter);

        Assert.Empty(page.Data);
        Assert.Equal(new PaginationMetadata(0, 10, 0, false, false), page.Pagination);
    }

    [Theory]
    [InlineData("/api/posts/abc")]     // EC-07
    [InlineData("/api/posts/999999")]
    [InlineData("/api/posts/-1")]
    public async Task Unknown_post_returns_404(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
