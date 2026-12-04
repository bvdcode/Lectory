// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using EasyExtensions.Mediator;
using EasyExtensions.Mediator.Contracts;
using Lectory.Server.Services;

namespace Lectory.Server.Handlers.Library
{
    internal record ReadMediaFiles : IRequest<string[]>;

    internal class ReadMediaFilesHandler(MediaLibrary media) : IRequestHandler<ReadMediaFiles, string[]>
    {
        public Task<string[]> Handle(ReadMediaFiles request, CancellationToken ct)
        {
            return Task.FromResult(media.ListFiles());
        }
    }
}
