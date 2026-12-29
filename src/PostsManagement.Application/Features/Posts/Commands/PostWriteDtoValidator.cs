using FluentValidation;
using PostsManagement.Application.Features.Posts.DTOs;
using PostsManagement.Domain.Entities;

namespace PostsManagement.Application.Features.Posts.Commands;

public sealed class PostWriteDtoValidator : AbstractValidator<PostWriteDto>
{
    public PostWriteDtoValidator()
    {
        Text(RuleFor(p => p.Title), Post.TitleMaxLength, "title");
        Text(RuleFor(p => p.Body), Post.BodyMaxLength, "body", trimmed: false);
        Text(RuleFor(p => p.Author), Post.AuthorMaxLength, "author");
        Text(RuleFor(p => p.Category), Post.CategoryMaxLength, "category");
    }

    private static void Text(
        IRuleBuilderInitial<PostWriteDto, string?> rule, int max, string name, bool trimmed = true) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(v => (trimmed ? v!.Trim() : v!).Length <= max)
            .WithMessage($"'{name}' must be at most {max} characters.")
            .Must(v => !v!.Contains('\0'))
            .WithMessage($"'{name}' must not contain the NUL character.")
            .OverridePropertyName(name);
}
