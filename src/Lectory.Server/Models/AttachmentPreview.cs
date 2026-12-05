// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Vadim Belov <https://belov.us>

using System.Net.Mime;

namespace Lectory.Server.Models
{
    internal static class AttachmentPreview
    {
        private const string HtmlContentType = "text/html; charset=utf-8";

        public const string DocumentPolicy =
            "sandbox; default-src 'none'; style-src 'unsafe-inline'; img-src data:; media-src data:; "
            + "font-src data:; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

        public static bool RequiresSandbox(string contentType)
            => contentType is HtmlContentType or "image/svg+xml";

        public static string? ContentType(string name) => Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".pdf" => MediaTypeNames.Application.Pdf,
            ".html" or ".htm" or ".xhtml" => HtmlContentType,
            ".svg" => "image/svg+xml",
            ".png" or ".apng" => "image/png",
            ".jpg" or ".jpeg" or ".jfif" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".avif" => "image/avif",
            ".bmp" => "image/bmp",
            ".ico" => "image/x-icon",
            ".tif" or ".tiff" => "image/tiff",
            ".heic" => "image/heic",
            ".heif" => "image/heif",
            ".jxl" => "image/jxl",
            ".mp4" or ".m4v" => "video/mp4",
            ".webm" => "video/webm",
            ".ogv" => "video/ogg",
            ".mov" => "video/quicktime",
            ".mp3" => "audio/mpeg",
            ".m4a" => "audio/mp4",
            ".wav" => "audio/wav",
            ".flac" => "audio/flac",
            ".ogg" or ".oga" or ".opus" => "audio/ogg",
            ".aac" => "audio/aac",
            ".txt" or ".md" or ".markdown" or ".log" or ".csv" or ".tsv" or ".rtf"
                or ".json" or ".jsonl" or ".ndjson" or ".xml" or ".rss" or ".atom" or ".xsl" or ".xsd"
                or ".yaml" or ".yml" or ".toml" or ".ini" or ".conf" or ".cfg" or ".env"
                or ".css" or ".scss" or ".sass" or ".less" or ".js" or ".mjs" or ".cjs" or ".jsx"
                or ".ts" or ".tsx" or ".cs" or ".fs" or ".java" or ".kt" or ".go" or ".rs" or ".rb"
                or ".py" or ".php" or ".sh" or ".ps1" or ".sql" or ".c" or ".h" or ".cpp" or ".hpp"
                or ".srt" or ".vtt" or ".ass" or ".ssa" => "text/plain; charset=utf-8",
            _ => null,
        };
    }
}
