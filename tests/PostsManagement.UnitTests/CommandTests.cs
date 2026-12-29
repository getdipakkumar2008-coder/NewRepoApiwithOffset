using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using PostsManagement.Application.Features.Posts.Commands;
using PostsManagement.Application.Features.Posts.DTOs;
using PostsManagement.Domain.Entities;

namespace PostsManagement.UnitTests;

public class CommandTests
{
    private static readonly PostWriteDto Valid = new(" Title ", "Body", "Author", "Category", true);
    private readonly FakePostRepository _repository = new();

    private CreatePostCommandHandler Create() => new(_repository, new PostWriteDtoValidator(),
        TimeProvider.System, NullLogger<CreatePostCommandHandler>.Instance);

    private UpdatePostCommandHandler Update() => new(_repository, new PostWriteDtoValidator(),
        TimeProvider.System, NullLogger<UpdatePostCommandHandler>.Instance);

    [Fact]
    public async Task Create_trims_stamps_and_saves()
    {
        var post = await Create().HandleAsync(new CreatePostCommand(Valid), CancellationToken.None);

        Assert.Equal("Title", post.Title);
        Assert.Equal(post.CreatedAt, post.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, post.CreatedAt.Kind);
        Assert.Equal(0, post.CreatedAt.Ticks % TimeSpan.TicksPerMicrosecond);
        Assert.Equal(1, _repository.Saves);
    }

    public static TheoryData<PostWriteDto, string> Invalid => new()
    {
        { Valid with { Title = null }, "title" },
        { Valid with { Title = "   " }, "title" },
        { Valid with { Title = new string('a', Post.TitleMaxLength + 1) }, "title" },
        { Valid with { Body = "" }, "body" },
        { Valid with { Body = new string('a', Post.BodyMaxLength + 1) }, "body" },
        { Valid with { Author = new string('a', Post.AuthorMaxLength + 1) }, "author" },
        { Valid with { Category = "a\0b" }, "category" },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public async Task Create_rejects_invalid_input(PostWriteDto input, string field)
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => Create().HandleAsync(new CreatePostCommand(input), CancellationToken.None));

        Assert.Equal(field, Assert.Single(error.Errors).PropertyName);
        Assert.Equal(0, _repository.Saves);
    }

    [Fact]
    public async Task Maximum_lengths_are_accepted()
    {
        var input = Valid with
        {
            Title = new string('a', Post.TitleMaxLength),
            Author = new string('b', Post.AuthorMaxLength),
            Category = new string('c', Post.CategoryMaxLength),
        };

        await Create().HandleAsync(new CreatePostCommand(input), CancellationToken.None);

        Assert.Equal(1, _repository.Saves);
    }

    [Fact]
    public async Task Update_and_delete_report_a_missing_post()
    {
        var delete = new DeletePostCommandHandler(_repository, NullLogger<DeletePostCommandHandler>.Instance);

        Assert.Null(await Update().HandleAsync(new UpdatePostCommand(9, Valid), CancellationToken.None));
        Assert.False(await delete.HandleAsync(new DeletePostCommand(9), CancellationToken.None));
        Assert.Equal(0, _repository.Saves);
    }

    [Fact]
    public async Task A_post_deleted_before_the_save_is_reported_as_missing() // EC-09
    {
        await Create().HandleAsync(new CreatePostCommand(Valid), CancellationToken.None);
        _repository.RowVanished = true;
        var delete = new DeletePostCommandHandler(_repository, NullLogger<DeletePostCommandHandler>.Instance);

        Assert.Null(await Update().HandleAsync(new UpdatePostCommand(1, Valid), CancellationToken.None));
        Assert.False(await delete.HandleAsync(new DeletePostCommand(1), CancellationToken.None));
    }

    [Fact]
    public void Domain_protects_its_invariants() =>
        Assert.Throws<ArgumentException>(() => new Post(" ", "b", "a", "c", false, DateTime.UtcNow));
}
