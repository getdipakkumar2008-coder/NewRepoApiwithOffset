using Microsoft.AspNetCore.Mvc;
using PostsManagement.Application.Common;
using PostsManagement.Application.Features.Posts.Commands;
using PostsManagement.Application.Features.Posts.DTOs;
using PostsManagement.Application.Features.Posts.Queries;

namespace PostsManagement.API.Controllers;

[ApiController]
[Route("api/posts")]
public sealed class PostsController : ControllerBase
{
    /// <summary>Lists posts, newest first, using offset/limit pagination, optionally filtered.</summary>
    /// <param name="handler">Query handler.</param>
    /// <param name="offset">Rows to skip (0 or more).</param>
    /// <param name="limit">Page size (1 to 100).</param>
    /// <param name="category">Exact category name; omit for all.</param>
    /// <param name="isPublished">true or false; omit for both.</param>
    /// <param name="cancellationToken">Request abort token.</param>
    [HttpGet]
    [ProducesResponseType<PagedResponse<PostSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<PostSummaryDto>>> GetPosts(
        [FromServices] IQueryHandler<GetPostsQuery, PagedResponse<PostSummaryDto>> handler,
        [FromQuery] int offset = PaginationDefaults.Offset,
        [FromQuery] int limit = PaginationDefaults.Limit,
        [FromQuery] string? category = null,
        [FromQuery] bool? isPublished = null,
        CancellationToken cancellationToken = default) =>
        Ok(await handler.HandleAsync(new GetPostsQuery(offset, limit, category, isPublished), cancellationToken));

    /// <summary>Gets one post.</summary>
    [HttpGet("{id:long}", Name = "GetPostById")]
    [ProducesResponseType<PostDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PostDto>> GetById(
        long id,
        [FromServices] IQueryHandler<GetPostByIdQuery, PostDto?> handler,
        CancellationToken cancellationToken)
    {
        var post = await handler.HandleAsync(new GetPostByIdQuery(id), cancellationToken);
        return post is null ? NotFound() : Ok(post);
    }

    /// <summary>Creates a post.</summary>
    [HttpPost]
    [ProducesResponseType<PostDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PostDto>> Create(
        PostWriteDto body,
        [FromServices] ICommandHandler<CreatePostCommand, PostDto> handler,
        CancellationToken cancellationToken)
    {
        var post = await handler.HandleAsync(new CreatePostCommand(body), cancellationToken);
        return CreatedAtRoute("GetPostById", new { id = post.Id }, post);
    }

    /// <summary>Replaces a post.</summary>
    [HttpPut("{id:long}")]
    [ProducesResponseType<PostDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PostDto>> Update(
        long id,
        PostWriteDto body,
        [FromServices] ICommandHandler<UpdatePostCommand, PostDto?> handler,
        CancellationToken cancellationToken)
    {
        var post = await handler.HandleAsync(new UpdatePostCommand(id, body), cancellationToken);
        return post is null ? NotFound() : Ok(post);
    }

    /// <summary>Deletes a post.</summary>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        long id,
        [FromServices] ICommandHandler<DeletePostCommand, bool> handler,
        CancellationToken cancellationToken) =>
        await handler.HandleAsync(new DeletePostCommand(id), cancellationToken) ? NoContent() : NotFound();
}
