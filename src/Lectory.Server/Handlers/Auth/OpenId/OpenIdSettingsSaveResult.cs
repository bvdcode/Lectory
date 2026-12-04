// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Handlers.Auth.OpenId
{
    internal enum OpenIdSettingsSaveResult
    {
        Saved,
        Invalid,
        OpenIdRequired,
    }
}
