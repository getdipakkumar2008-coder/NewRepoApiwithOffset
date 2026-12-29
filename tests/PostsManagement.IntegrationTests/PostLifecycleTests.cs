using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using PostsManagement.Application.Common;
using PostsManagement.Application.Features.Posts.DTOs;
using PostsManagement.Application.Interfaces;
using PostsManagement.Infrastructure.Repositories;

namespace PostsManagement.IntegrationTests;

/// <summary>Tests that change data; this class has its own database.</summary>
public class PostLifecycleTests(PostsApiFixture fixture) : IClassFixture<PostsApiFixture>
{
    private readonly HttpClient _client = fixture.CreateClient();
    private static readonly PostWriteDto Valid = new("Title", "Body", "Author", "Technology", true);

    private async Task<PostDto> CreateAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/posts", Valid);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var post = (await response.Content.ReadFromJsonAsync<PostDto>())!;
        Assert.EndsWith($"/api/posts/{post.Id}", response.Headers.Location!.ToString());
        return post;
    }

    [Fact]
    public async Task Create_read_update_delete()
    {
        var created = await CreateAsync();
        Assert.True(created.Id > 500, "identity sequence must continue after the seed");
        Assert.Equal(created, await _client.GetFromJsonAsync<PostDto>($"/api/posts/{created.Id}"));

        var update = await _client.PutAsJsonAsync($"/api/posts/{created.Id}", Valid with { Title = "Changed" });
        var updated = (await update.Content.ReadFromJsonAsync<PostDto>())!;
        Assert.Equal("Changed", updated.Title);
        Assert.Equal(created.CreatedAt, updated.CreatedAt);
        Assert.True(updated.UpdatedAt >= created.UpdatedAt);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/posts/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/posts/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"/api/posts/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.PutAsJsonAsync($"/api/posts/{created.Id}", Valid)).StatusCode);
    }

    [Theory]
    [InlineData("")]                        // EC-08
    [InlineData("{bad")]
    [InlineData("null")]
    [InlineData("""{"title":"only"}""")]
    [InlineData("""{"title":"a\u0000","body":"b","author":"c","category":"d"}""")]
    public async Task Bad_bodies_return_400(string json)
    {
        var response = await _client.PostAsync("/api/posts",
            new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Concurrent_change_is_detected() // EC-09
    {
        var id = (await CreateAsync()).Id;
        using var first = fixture.Services.CreateScope();
        using var second = fixture.Services.CreateScope();
        var a = first.ServiceProvider.GetRequiredService<IPostRepository>();
        var b = second.ServiceProvider.GetRequiredService<IPostRepository>();
        var stale = (await a.GetForUpdateAsync(id, default))!;
        var fresh = (await b.GetForUpdateAsync(id, default))!;

        fresh.Update("B", "b", "b", "b", true, DateTime.UtcNow);
        await b.SaveChangesAsync(default);
        stale.Update("A", "a", "a", "a", true, DateTime.UtcNow);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => a.SaveChangesAsync(default));
    }

    [Theory]
    [InlineData("PUT", "DELETE FROM", HttpStatusCode.NotFound)]
    [InlineData("DELETE", "DELETE FROM", HttpStatusCode.NotFound)]
    [InlineData("PUT", "UPDATE", HttpStatusCode.Conflict)]
    [InlineData("DELETE", "UPDATE", HttpStatusCode.Conflict)]
    public async Task A_write_that_loses_a_race_gets_404_or_409(string method, string rival, HttpStatusCode expected) // EC-09
    {
        var id = (await CreateAsync()).Id;
        var sql = rival == "UPDATE" ? """UPDATE "Posts" SET "Title" = 'rival'""" : """DELETE FROM "Posts" """;
        using var racing = fixture.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
            services.AddScoped<IPostRepository>(provider => new RacingRepository(
                ActivatorUtilities.CreateInstance<PostRepository>(provider),
                postId => fixture.ExecuteAsync($"""{sql} WHERE "Id" = {postId}""")))));
        using var request = new HttpRequestMessage(new HttpMethod(method), $"/api/posts/{id}")
        {
            Content = method == "PUT" ? JsonContent.Create(Valid) : null,
        };

        var response = await racing.CreateClient().SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Rerunning_the_seed_does_not_reuse_a_deleted_id() // FR-10
    {
        var deleted = (await CreateAsync()).Id;
        await _client.DeleteAsync($"/api/posts/{deleted}");

        await fixture.ExecuteAsync(await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "003_seed_posts.sql")));

        Assert.True((await CreateAsync()).Id > deleted);
    }

    [Fact]
    public async Task Unexpected_errors_do_not_leak_details() // FR-11
    {
        using var broken = fixture.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
            services.AddScoped<IPostRepository>(_ => throw new InvalidOperationException("secret-detail"))));

        var response = await broken.CreateClient().GetAsync("/api/posts");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("secret-detail", await response.Content.ReadAsStringAsync());
    }
}
