// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Lectory.Server.Auth;
using Lectory.Server.Handlers.Library;
using Lectory.Server.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lectory.Server.Controllers
{
    [ApiController, Authorize, AutoValidateAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Route("api/library/favorites")]
    public class CourseFavoritesController(IMediator mediator) : ControllerBase
    {
        private Guid UserId => Session.GetUserId(User)!.Value;

        [HttpGet]
        public Task<Guid[]> GetAsync(CancellationToken ct) => mediator.Send(new ReadCourseFavorites(UserId), ct);

        [HttpPut("{id:guid}")]
        public Task<IActionResult> SaveAsync(Guid id, CancellationToken ct) => ChangeAsync(id, true, ct);

        [HttpDelete("{id:guid}")]
        public Task<IActionResult> RemoveAsync(Guid id, CancellationToken ct) => ChangeAsync(id, false, ct);

        private async Task<IActionResult> ChangeAsync(Guid id, bool saved, CancellationToken ct)
            => await mediator.Send(new SetCourseFavorite(UserId, id, saved), ct) switch
            {
                LibraryWriteStatus.Saved => NoContent(),
                LibraryWriteStatus.Missing => NotFound(),
                _ => throw new InvalidOperationException("Unexpected favorite write result."),
            };
    }
}
