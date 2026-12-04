// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server.Auth;
using Lectory.Server.Handlers.Library;
using Lectory.Server.Models;
using Lectory.Server.Models.Dto;
using Lectory.Server.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lectory.Server.Controllers
{
    [ApiController]
    [Authorize]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Route("api/library")]
    public class LibraryController(IMediator mediator) : ControllerBase
    {
        [HttpGet("categories")]
        public Task<CategoryDto[]> ReadCategoriesAsync(CancellationToken ct)
            => mediator.Send(new ReadCategories(), ct);

        [HttpGet("categories/{id:guid}")]
        public async Task<ActionResult<CategoryShelfDto>> ReadCategoryAsync(Guid id, CancellationToken ct)
            => await mediator.Send(new ReadCategory(id), ct) is { } category ? Ok(category) : NotFound();

        [HttpGet("lessons/{id:guid}")]
        public async Task<ActionResult<LessonDto>> ReadLessonAsync(Guid id, CancellationToken ct)
            => await mediator.Send(new ReadLesson(id, User.IsInRole(Session.AdminRole)), ct) is { } lesson ? Ok(lesson) : NotFound();

        [HttpGet("lessons/{id:guid}/video")]
        [HttpHead("lessons/{id:guid}/video")]
        public async Task<IActionResult> ReadVideoAsync(Guid id, CancellationToken ct)
            => await mediator.Send(new ReadVideoFile(id), ct) is { } file
                ? PhysicalFile(file.PhysicalPath, file.ContentType, enableRangeProcessing: true)
                : NotFound();

        [Authorize(Roles = Session.AdminRole)]
        [HttpGet("files")]
        public Task<string[]> ReadMediaFilesAsync(CancellationToken ct)
            => mediator.Send(new ReadMediaFiles(), ct);

        [Authorize(Roles = Session.AdminRole)]
        [HttpPost("categories")]
        public async Task<IActionResult> CreateCategoryAsync(CategoryInput input, CancellationToken ct)
            => WriteResult(await mediator.Send(new SaveCategory(null, input), ct));

        [Authorize(Roles = Session.AdminRole)]
        [HttpPut("categories/{id:guid}")]
        public async Task<IActionResult> UpdateCategoryAsync(Guid id, CategoryInput input, CancellationToken ct)
            => WriteResult(await mediator.Send(new SaveCategory(id, input), ct));

        [Authorize(Roles = Session.AdminRole)]
        [HttpDelete("categories/{id:guid}")]
        public async Task<IActionResult> DeleteCategoryAsync(Guid id, CancellationToken ct)
            => WriteResult(new(await mediator.Send(new DeleteCategory(id), ct)));

        [Authorize(Roles = Session.AdminRole)]
        [HttpPost("lessons")]
        public async Task<IActionResult> CreateLessonAsync(LessonInput input, CancellationToken ct)
            => WriteResult(await mediator.Send(new SaveLesson(null, input), ct));

        [Authorize(Roles = Session.AdminRole)]
        [HttpPut("lessons/{id:guid}")]
        public async Task<IActionResult> UpdateLessonAsync(Guid id, LessonInput input, CancellationToken ct)
            => WriteResult(await mediator.Send(new SaveLesson(id, input), ct));

        [Authorize(Roles = Session.AdminRole)]
        [HttpDelete("lessons/{id:guid}")]
        public async Task<IActionResult> DeleteLessonAsync(Guid id, CancellationToken ct)
            => await mediator.Send(new DeleteLesson(id), ct) ? NoContent() : NotFound();

        private IActionResult WriteResult(LibraryWriteResult result) => result.Status switch
        {
            LibraryWriteStatus.Saved => result.Id is Guid id ? Ok(new { id }) : NoContent(),
            LibraryWriteStatus.Missing => NotFound(),
            LibraryWriteStatus.CategoryNotEmpty => Conflict(),
            LibraryWriteStatus.InvalidInput => BadRequest(),
            _ => throw new InvalidOperationException($"Unexpected library write status: {result.Status}"),
        };
    }
}
