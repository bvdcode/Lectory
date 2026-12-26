// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server.Auth;
using Lectory.Server.Handlers.Library;
using Lectory.Server.Models;
using Lectory.Server.Models.Dto;
using Lectory.Server.Models.Requests;
using Lectory.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Lectory.Server.Controllers
{
    [ApiController]
    [Authorize]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Route("api/library")]
    public class LibraryController(IMediator mediator) : ControllerBase
    {
        private const int ImmutableAssetCacheSeconds = 365 * 24 * 60 * 60;

        [HttpGet("search")]
        public Task<LibrarySearchHitDto[]> SearchAsync(
            [FromQuery, MaxLength(LibrarySearchQuery.MaxLength)] string? q, CancellationToken ct)
            => mediator.Send(new SearchLibrary(Session.GetUserId(User)!.Value, q), ct);

        [HttpGet("catalog")]
        public Task<CatalogEntryDto[]> ReadCatalogIndexAsync(CancellationToken ct)
            => mediator.Send(new ReadCatalogIndex(), ct);

        [HttpGet("catalog/matches")]
        public Task<Guid[]> FindCatalogMatchesAsync(
            [FromQuery, MaxLength(LibrarySearchQuery.MaxLength)] string? q, CancellationToken ct)
            => mediator.Send(new FindCatalogMatches(Session.GetUserId(User)!.Value, q), ct);

        [HttpGet("catalog/cards")]
        public Task<CourseDto[]> ReadCatalogCardsAsync([FromQuery, MaxLength(32)] Guid[] ids, CancellationToken ct)
            => mediator.Send(new ReadCourses(ids), ct);

        [HttpGet("categories")]
        public Task<CourseDto[]> ReadCoursesAsync(CancellationToken ct)
            => mediator.Send(new ReadCourses(), ct);

        [HttpGet("categories/{id:guid}")]
        public async Task<ActionResult<CourseShelfDto>> ReadCourseAsync(Guid id, CancellationToken ct)
            => await mediator.Send(new ReadCourse(id), ct) is { } course ? Ok(course) : NotFound();

        [HttpGet("categories/{id:guid}/cover")]
        [ResponseCache(Duration = ImmutableAssetCacheSeconds, Location = ResponseCacheLocation.Any)]
        public async Task<IActionResult> ReadCourseCoverAsync(Guid id, CancellationToken ct)
        {
            MediaFile? cover = await mediator.Send(new ReadCourseCover(id), ct);
            if (cover is null)
            {
                return NotFound();
            }
            Response.Headers.XContentTypeOptions = "nosniff";
            return PhysicalFile(cover.PhysicalPath, cover.ContentType);
        }

        [Authorize(Roles = Session.AdminRole)]
        [HttpGet("authors")]
        public Task<string[]> ReadAuthorNamesAsync(CancellationToken ct)
            => mediator.Send(new ReadAuthorNames(), ct);

        [HttpGet("lessons/{id:guid}")]
        public async Task<ActionResult<LessonDto>> ReadLessonAsync(Guid id, CancellationToken ct)
            => await mediator.Send(new ReadLesson(id, User.IsInRole(Session.AdminRole)), ct) is { } lesson ? Ok(lesson) : NotFound();

        [HttpGet("lessons/{id:guid}/video")]
        [HttpHead("lessons/{id:guid}/video")]
        public async Task<IActionResult> ReadVideoAsync(Guid id, CancellationToken ct)
        {
            LessonMediaReadResult result = await mediator.Send(new ReadVideoFile(id), ct);
            if (result.File is not MediaFile file)
            {
                string reason = result.Status.ToString();
                Response.Headers["X-Lectory-Media-Error"] = reason;
                return Problem(statusCode: StatusCodes.Status404NotFound,
                    extensions: new Dictionary<string, object?> { ["reason"] = reason });
            }
            if (file.ContentType.StartsWith("video/", StringComparison.Ordinal)
                && Request.Headers["Sec-Fetch-Mode"] == "navigate")
            {
                return Forbid();
            }
            return PhysicalFile(file.PhysicalPath, file.ContentType, enableRangeProcessing: true);
        }

        [HttpGet("lessons/{id:guid}/video-info")]
        public async Task<ActionResult<LessonVideoInfoDto>> ReadVideoInfoAsync(Guid id, CancellationToken ct)
            => await mediator.Send(new ReadLessonVideoInfo(id), ct) is { } info ? Ok(info) : NotFound();

        [Authorize(Roles = Session.AdminRole)]
        [HttpGet("files")]
        public Task<string[]> ReadMediaFilesAsync(CancellationToken ct)
            => mediator.Send(new ReadMediaFiles(), ct);

        [Authorize(Roles = Session.AdminRole)]
        [RequestSizeLimit(CourseInput.MaximumRequestBytes)]
        [HttpPost("categories")]
        public async Task<IActionResult> CreateCourseAsync(CourseInput input, CancellationToken ct)
            => WriteResult(await mediator.Send(new SaveCourse(null, input), ct));

        [Authorize(Roles = Session.AdminRole)]
        [RequestSizeLimit(CourseInput.MaximumRequestBytes)]
        [HttpPut("categories/{id:guid}")]
        public async Task<IActionResult> UpdateCourseAsync(Guid id, CourseInput input, CancellationToken ct)
            => WriteResult(await mediator.Send(new SaveCourse(id, input), ct));

        [Authorize(Roles = Session.AdminRole)]
        [HttpDelete("categories/{id:guid}")]
        public async Task<IActionResult> DeleteCourseAsync(Guid id, [FromQuery] bool includeLessons, CancellationToken ct)
            => WriteResult(new(await mediator.Send(new DeleteCourse(id, includeLessons), ct)));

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
            => WriteResult(new(await mediator.Send(new DeleteLesson(id), ct)));

        [HttpGet("lessons/{id:guid}/preview")]
        [ResponseCache(Duration = ImmutableAssetCacheSeconds, Location = ResponseCacheLocation.Any)]
        public async Task<IActionResult> PreviewAsync(Guid id, [FromQuery] bool poster, CancellationToken ct)
        {
            if (await mediator.Send(new ReadLessonPreview(id, poster), ct) is not LessonPreviewFile file)
            {
                return NotFound();
            }
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(file.Image, file.ContentType);
        }

        [Authorize(Roles = Session.AdminRole)]
        [RequestSizeLimit(CourseInput.MaximumCoverBytes + 16 * 1024)]
        [HttpPut("lessons/{id:guid}/cover")]
        public async Task<IActionResult> SetLessonCoverAsync(Guid id, IFormFile file, CancellationToken ct)
            => WriteResult(new(await mediator.Send(new WriteLessonCover(id, file), ct)));

        [Authorize(Roles = Session.AdminRole)]
        [HttpDelete("lessons/{id:guid}/cover")]
        public async Task<IActionResult> RemoveLessonCoverAsync(Guid id, CancellationToken ct)
            => WriteResult(new(await mediator.Send(new WriteLessonCover(id, null), ct)));

        [HttpGet("lessons/{id:guid}/timeline.vtt")]
        public async Task<IActionResult> ReadTimelineAsync(Guid id, CancellationToken ct)
            => await mediator.Send(new ReadLessonTimeline(id), ct) is LessonTimeline timeline
                ? Content(SubtitleFiles.WriteWebVtt(timeline.Cues()), "text/vtt")
                : NotFound();

        [HttpGet("lessons/{id:guid}/timeline/{index:int}")]
        [ResponseCache(Duration = ImmutableAssetCacheSeconds, Location = ResponseCacheLocation.Any)]
        public async Task<IActionResult> ReadTimelineFrameAsync(Guid id, int index, string? revision, CancellationToken ct)
            => await mediator.Send(new ReadLessonTimelineFrame(id, index, revision), ct) is string file
                ? PhysicalFile(file, "image/png")
                : NotFound();

        [Authorize(Roles = Session.AdminRole), HttpPost("categories/{course:guid}/blocks")]
        public async Task<IActionResult> AddBlockAsync(Guid course, CourseBlockInput input, CancellationToken ct)
            => WriteResult(await mediator.Send(new WriteCourseBlock(course, null, input), ct));

        [Authorize(Roles = Session.AdminRole), HttpPut("categories/{course:guid}/blocks/{id:guid}")]
        public async Task<IActionResult> UpdateBlockAsync(Guid course, Guid id, CourseBlockInput input, CancellationToken ct)
            => WriteResult(await mediator.Send(new WriteCourseBlock(course, id, input), ct));

        [Authorize(Roles = Session.AdminRole), HttpDelete("categories/{course:guid}/blocks/{id:guid}")]
        public async Task<IActionResult> DeleteBlockAsync(Guid course, Guid id, CancellationToken ct)
            => WriteResult(await mediator.Send(new WriteCourseBlock(course, id, null), ct));

        private IActionResult WriteResult(LibraryWriteResult result) => result.Status switch
        {
            LibraryWriteStatus.Saved => result.Id is Guid id ? Ok(new { id }) : NoContent(),
            LibraryWriteStatus.Missing => NotFound(),
            LibraryWriteStatus.CourseNotEmpty => Conflict(),
            LibraryWriteStatus.Changed => StatusCode(StatusCodes.Status412PreconditionFailed),
            LibraryWriteStatus.InvalidInput => BadRequest(),
            LibraryWriteStatus.StorageUnavailable => StatusCode(StatusCodes.Status503ServiceUnavailable),
            _ => throw new InvalidOperationException($"Unexpected library write status: {result.Status}"),
        };
    }
}
