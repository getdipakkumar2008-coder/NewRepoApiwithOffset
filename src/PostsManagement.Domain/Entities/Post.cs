using PostsManagement.Domain.Common;

namespace PostsManagement.Domain.Entities;

public class Post : Entity
{
    public const int TitleMaxLength = 250;
    public const int AuthorMaxLength = 150;
    public const int CategoryMaxLength = 100;
    public const int BodyMaxLength = 100_000;

    private Post() { } // used by EF Core

    public Post(string title, string body, string author, string category, bool isPublished, DateTime utcNow)
    {
        CreatedAt = ToStoragePrecision(utcNow);
        Apply(title, body, author, category, isPublished, CreatedAt);
    }

    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public string Author { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public bool IsPublished { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public void Update(string title, string body, string author, string category, bool isPublished, DateTime utcNow) =>
        Apply(title, body, author, category, isPublished, ToStoragePrecision(utcNow));

    private void Apply(string title, string body, string author, string category, bool isPublished, DateTime at)
    {
        Title = Required(title, TitleMaxLength, nameof(title)).Trim();
        Body = Required(body, BodyMaxLength, nameof(body));
        Author = Required(author, AuthorMaxLength, nameof(author)).Trim();
        Category = Required(category, CategoryMaxLength, nameof(category)).Trim();
        IsPublished = isPublished;
        UpdatedAt = at;
    }

    private static string Required(string value, int maxLength, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        return value.Trim().Length <= maxLength
            ? value
            : throw new ArgumentException($"Must be at most {maxLength} characters.", name);
    }

    // PostgreSQL timestamps keep microseconds; .NET keeps 100 ns ticks.
    private static DateTime ToStoragePrecision(DateTime value) =>
        new(value.Ticks - value.Ticks % TimeSpan.TicksPerMicrosecond, DateTimeKind.Utc);
}
