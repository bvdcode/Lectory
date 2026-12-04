// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using Lectory.Server.Models.Dto;

namespace Lectory.Server.Models
{
    internal record AccountActivity(List<AccountSessionDto> Active, List<AccountSessionDto> History);
}
