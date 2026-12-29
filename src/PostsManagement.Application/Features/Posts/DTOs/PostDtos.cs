using PostsManagement.Domain.Entities;

namespace PostsManagement.Application.Features.Posts.DTOs;

public sealed record PostSummaryDto(
    long Id, string Title, string Author, string Category, bool IsPublished, DateTime CreatedAt);

public sealed record PostDto(
    long Id, string Title, string Body, string Author, string Category,
    bool IsPublished, DateTime CreatedAt, DateTime UpdatedAt);

/// <summary>Body of POST and PUT requests.</summary>
public sealed record PostWriteDto(
    string? Title, string? Body, string? Author, string? Category, bool IsPublished = false);

internal static class PostMappings
{
    public static PostSummaryDto ToSummary(this Post p) =>
        new(p.Id, p.Title, p.Author, p.Category, p.IsPublished, p.CreatedAt);

    public static PostDto ToDto(this Post p) =>
        new(p.Id, p.Title, p.Body, p.Author, p.Category, p.IsPublished, p.CreatedAt, p.UpdatedAt);
}
