// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Lectory.Server.Auth;
using Lectory.Server.Handlers.Notifications;
using Lectory.Server.Models.Requests;
using Lectory.Server.Notifications;

namespace Lectory.Server.Controllers
{
    [ApiController, Authorize, AutoValidateAntiforgeryToken, Route("api/push")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class PushController(IMediator mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetAsync(CancellationToken ct)
        {
            Guid userId = Session.GetUserId(User)!.Value;
            return Ok(await mediator.Send(new ReadPushSettings(userId, PushDeviceCookie.Read(HttpContext)), ct));
        }

        [HttpPut]
        public async Task<IActionResult> PutAsync(PushSubscriptionInput input, CancellationToken ct)
        {
            if (!input.IsValid())
            {
                return BadRequest();
            }
            Guid userId = Session.GetUserId(User)!.Value;
            Guid? id = await mediator.Send(new RegisterPushDevice(userId, PushDeviceCookie.Read(HttpContext), input), ct);
            if (id is null)
            {
                return Conflict();
            }
            PushDeviceCookie.Write(HttpContext, id.Value);
            return NoContent();
        }

        [HttpDelete]
        public async Task<IActionResult> DeleteAsync(CancellationToken ct)
        {
            if (PushDeviceCookie.Read(HttpContext) is Guid id)
            {
                await mediator.Send(new RemovePushDevice(id, Session.GetUserId(User)!.Value), ct);
            }
            PushDeviceCookie.Clear(HttpContext);
            return NoContent();
        }
    }
}
