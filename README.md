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

Put videos into the mounted directory. Subdirectories are supported. Sign in as an administrator and choose **Add course**. You can choose or create an author and attach a JPEG, PNG, or WebP cover up to 4 MiB. Open the course, choose **Add lesson**, and select a video from the media directory. Signed-in users can browse the same library and seek within videos using the browser player.

Lectory recognizes MP4, M4V, WebM and Ogg video files. The browser must support the file's video and audio codecs. MP4 with H.264 and AAC works across common browsers. If you move or rename a source file, update the lesson's file selection in Lectory. Deleting a lesson removes its catalog entry and keeps the file in the media directory. Back up the PostgreSQL database and the media directory to preserve your library.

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

Set `LECTORY_TEST_POSTGRES` to a connection string whose login can create and drop isolated test databases. Run `dotnet test src/Lectory.slnx -c Release`. From the client directory run `npm run lint`, `npm test` and `npm run build`.

```sh
dotnet ef migrations add MigrationName --project src/Lectory.Server \
  --configuration Migrations --output-dir Migrations

dotnet publish src/Lectory.Server -c Release
```

Lectory uses the application foundation from [Tusklet](https://github.com/bvdcode/Tusklet). Both projects use the [MIT License](LICENSE).
