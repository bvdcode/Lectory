<p align="center">
  <img src="src/lectory.client/src/shared/assets/lectory.svg" alt="" width="80" height="80">
</p>

<h1 align="center">Lectory</h1>

<p align="center">A self-hosted library for your video lessons.</p>

[![CI](https://github.com/bvdcode/Lectory/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/bvdcode/Lectory/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/bvdcode/Lectory)](https://github.com/bvdcode/Lectory/releases/latest)
[![Docker Hub](https://img.shields.io/docker/pulls/bvdcode/lectory?logo=docker)](https://hub.docker.com/r/bvdcode/lectory)
[![MIT](https://img.shields.io/github/license/bvdcode/Lectory)](LICENSE)

## Run Lectory

Create a UTF-8 PostgreSQL database and a login with permission to manage its schema. Lectory applies migrations at startup. Use a PostgreSQL host reachable from inside the container.

Create a dedicated media directory on the Docker host. Replace `/absolute/path/to/videos` below with its absolute path and bind-mount it at `/media` in the container with write access. Lectory stores uploaded videos and course covers there, so they persist when the container is replaced.

```sh
export LECTORY_PG_HOST='<postgres host>'
export LECTORY_PG_DATABASE=lectory
export LECTORY_PG_USERNAME=lectory
export LECTORY_PG_PASSWORD='<password>'

docker run -d --name lectory --restart unless-stopped \
  -p 127.0.0.1:8080:8080 \
  -e LECTORY_PG_HOST -e LECTORY_PG_DATABASE \
  -e LECTORY_PG_USERNAME -e LECTORY_PG_PASSWORD \
  --mount 'type=bind,src=/absolute/path/to/videos,dst=/media' \
  bvdcode/lectory:latest
```

Set `LECTORY_PG_PORT` if PostgreSQL uses a port other than 5432. Releases publish Linux amd64 and arm64 images to [Docker Hub](https://hub.docker.com/r/bvdcode/lectory) and [GHCR](https://github.com/bvdcode/Lectory/pkgs/container/lectory). To pull from GHCR, use `ghcr.io/bvdcode/lectory:latest`. Use a versioned tag from [GitHub Releases](https://github.com/bvdcode/Lectory/releases) to pin an installation.

The container prepares the mounted media directory and runs Lectory as an unprivileged user.

Open [localhost:8080](http://localhost:8080) and create the first administrator account. To watch from other devices, serve Lectory over HTTPS. Set the proxy IP address or CIDR in **Administration → Trusted proxy** or initially via `LECTORY_TRUSTED_PROXY_NETWORK`. Have the proxy preserve the public `Host` header and forward the original HTTPS scheme.

## Add courses and video lessons

Sign in as an administrator and choose **Add course**. Add a title, an optional author and a cover (JPEG, PNG, WebP or AVIF, up to 4 MiB). Open the course and drop a video onto the lessons section, or choose **Add lesson → Video lesson** to select one from your device. Edit the suggested title and choose **Upload video**. After the upload, the lesson opens in the player.

Videos upload in 8 MiB requests. Pause and resume in the form. After reloading the page, select the same file in the same browser to continue from the last saved byte. Course covers are stored under `/media/courses/<course-id>/covers`, and uploaded videos under `/media/courses/<course-id>/lessons/<upload-id>`. Existing catalog entries keep their original paths. Administrators can delete a lesson or confirm deletion of an entire course in its editor. Deletion removes the selected material, notes and progress. Lectory retains videos referenced by other lessons and media supplied outside its managed directories. Pending file cleanup resumes after a restart.

The library displays 12 courses per page. Use the category, school and tag filters together, or resume a recent unfinished course from the home page. Recommendations use categories, tags and schools from courses you have studied. Administrators can set a category and tags in the course editor. These labels travel with course imports.

Each account has its own viewing history and timestamped lesson notes. Lectory remembers the playback position and counts distinct watched intervals. Watching 90% completes a lesson. Course progress averages all its lessons, including partial views. Signed-in devices receive live progress updates.

Courses can contain a flat list or optional blocks. In the course footer, choose **Add lesson → Add block**, set its order and select the lessons that belong to it. Removing a block returns its lessons to the course list.

**Add lesson → Quiz** opens the editor. Questions and answers can have their own photos, including image-only answers. Mark one or more correct answers per question. The server checks submissions and completes the lesson when every question is answered correctly. Replacing a quiz starts a new revision.

Import a UTF-8 JSON file for a text quiz, or a ZIP with `quiz.json` at its root and referenced images under `images/`. Answers use zero-based indices. The quiz editor also exports ZIP files. Packages are limited to 32 MiB, with up to 4 MiB per photo. Back up `/media/courses/<course-id>/quizzes` with the rest of the library.

```json
{"title":"Colour","questions":[{"text":"Select the green swatch.","choices":[{"image":"images/green.avif"},{"text":"Blue"}],"correct":[0]}]}
```

Mediana checks the container and video track when an upload is published. It creates a preview near three seconds (the midpoint for short clips) under `/media/previews`. Older lessons acquire a preview when first opened. The player streams the original quality using HTTP byte ranges. For playback across browsers, MP4 with H.264 video and AAC audio is recommended. Supported file types are MP4, M4V, WebM and OGV. Playback requires a browser that supports the video's codecs. Back up the PostgreSQL database and the media directory to preserve your library.

## Transfer a course

An administrator can create an import link in the course editor. On the receiving instance, an administrator chooses **Import course** from the library's add menu, pastes the link and reviews the course before importing. Each link can start one import within seven days. Previewing it does not reserve it. Once copying starts, only that transfer can download the files. After saving the course, the receiver acknowledges completion and the source closes the link.

The receiving server copies the cover, course structure, videos, quizzes, lesson attachments and subtitles in the background. Viewing history and personal notes belong to each installation. Administrators can follow the current lesson or file and the percentage on a muted library card, including after refreshing or reopening the library. The card opens the transfer details and becomes a course card when the copy finishes. Keep the source course available until then.

A link issued by the receiving instance copies the course locally, even when its public hostname resolves to a private address. Both instances must support single-use imports when transferring between servers. Public source instances use HTTPS. For a source on a private network, set `LECTORY_TRANSFER_TRUSTED_ORIGINS` on the receiving instance to the exact origin, including the scheme and port. Separate multiple origins with commas.

## OpenID Connect

1. Sign in as an administrator and open **Administration**. Copy the callback URL for OpenID Connect.
2. In your provider, create a confidential client and register that callback URL. Enable authorization code flow with PKCE.
3. Enter the HTTPS issuer URL, client ID and client secret in Lectory, then enable OpenID sign-in.
4. Link your account in **Profile settings**. Other users can sign in when **Create accounts on first sign-in** is enabled. They can view the library while the administrator manages its contents.

For an OpenID-only instance, sign in through OpenID as the administrator before turning off password sign-in. Turn password sign-in back on before changing the provider connection.

## Development

Install the .NET 11 SDK, the EF 11 CLI, Node.js 26 and PostgreSQL. Set the `LECTORY_PG_*` variables and point `LECTORY_MEDIA_ROOT` at your local video directory, or use `data/media` under the server content root.

```sh
dotnet run --project src/Lectory.Server

# In a second terminal
cd src/lectory.client
npm ci
npm run dev
```

To point the Vite dev server at an existing Lectory API, set `LECTORY_DEV_API_URL` in `src/lectory.client/.env.development.local` to its base URL. The dev browser uses a separate login session.

Set `LECTORY_TEST_POSTGRES` to a connection string whose login can create and drop isolated test databases. Run `dotnet test src/Lectory.slnx -c Release`. From the client directory run `npm run lint`, `npm test` and `npm run build`.

```sh
dotnet ef migrations add MigrationName --project src/Lectory.Server \
  --configuration Migrations --output-dir Migrations

dotnet publish src/Lectory.Server -c Release
```
