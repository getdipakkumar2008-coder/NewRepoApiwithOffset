using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PostsManagement.Domain.Entities;

namespace PostsManagement.Infrastructure.Persistence.Configurations;

public sealed class PostConfiguration : IEntityTypeConfiguration<Post>
{
    // The columns are "timestamp without time zone" holding UTC values.
    private static readonly ValueConverter<DateTime, DateTime> UtcConverter = new(
        v => DateTime.SpecifyKind(v, DateTimeKind.Unspecified),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    public void Configure(EntityTypeBuilder<Post> builder)
    {
        builder.ToTable("Posts");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).UseIdentityByDefaultColumn();

        builder.Property(p => p.Title).HasMaxLength(Post.TitleMaxLength).IsRequired();
        builder.Property(p => p.Body).HasColumnType("text").IsRequired();
        builder.Property(p => p.Author).HasMaxLength(Post.AuthorMaxLength).IsRequired();
        builder.Property(p => p.Category).HasMaxLength(Post.CategoryMaxLength).IsRequired();
        builder.Property(p => p.IsPublished).IsRequired();
        builder.Property(p => p.CreatedAt).HasColumnType("timestamp without time zone").HasConversion(UtcConverter);
        builder.Property(p => p.UpdatedAt).HasColumnType("timestamp without time zone").HasConversion(UtcConverter);

        // PostgreSQL's system column xmin: optimistic concurrency without a real column.
        builder.Property<uint>("Version").IsRowVersion();

        builder.HasIndex(p => new { p.CreatedAt, p.Id })
            .IsDescending(true, true)
            .HasDatabaseName("IX_Posts_CreatedAt_Id");

        builder.HasIndex(p => new { p.Category, p.CreatedAt, p.Id })
            .IsDescending(false, true, true)
            .HasDatabaseName("IX_Posts_Category_CreatedAt_Id");

        // A second index on the same columns needs its own name in the EF model.
        builder.HasIndex(p => new { p.CreatedAt, p.Id }, "IX_Posts_Published_CreatedAt_Id")
            .IsDescending(true, true)
            .HasFilter("\"IsPublished\"");
    }
}
