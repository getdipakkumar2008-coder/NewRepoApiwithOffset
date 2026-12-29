namespace PostsManagement.Application.Interfaces;

/// <summary>Null means "do not filter on this field".</summary>
public sealed record PostFilter(string? Category = null, bool? IsPublished = null);
