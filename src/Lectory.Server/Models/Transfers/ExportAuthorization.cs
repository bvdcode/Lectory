// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Net;

namespace Lectory.Server.Models.Transfers
{
    internal record ExportAuthorization(Guid? CourseId = null, HttpStatusCode Denial = HttpStatusCode.NotFound);
}
