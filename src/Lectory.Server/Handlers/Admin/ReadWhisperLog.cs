// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Models;
using Lectory.Server.Services;

namespace Lectory.Server.Handlers.Admin
{
    internal record ReadWhisperLog(int Offset) : IRequest<WhisperLogEntry[]>;

    internal class ReadWhisperLogHandler(WhisperLog log) : IRequestHandler<ReadWhisperLog, WhisperLogEntry[]>
    {
        public Task<WhisperLogEntry[]> Handle(ReadWhisperLog request, CancellationToken ct) => log.ReadAsync(ct, request.Offset);
    }
}
