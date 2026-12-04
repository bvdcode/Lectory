// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

namespace Lectory.Server.Notifications
{
    internal static class PushDeviceCookie
    {
        private const string Name = "__Host-Lectory.Push";

        public static Guid? Read(HttpContext http)
        {
            return Guid.TryParseExact(http.Request.Cookies[Name], "N", out Guid id) ? id : null;
        }

        public static void Write(HttpContext http, Guid id)
        {
            http.Response.Cookies.Append(Name, id.ToString("N"), new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                Path = "/",
                SameSite = SameSiteMode.Lax,
                MaxAge = TimeSpan.FromDays(365),
            });
        }

        public static void Clear(HttpContext http)
        {
            http.Response.Cookies.Delete(Name, new CookieOptions { Secure = true, Path = "/" });
        }
    }
}
