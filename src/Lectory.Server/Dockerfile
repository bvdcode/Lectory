FROM --platform=$BUILDPLATFORM node:26-bookworm-slim AS node

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

RUN apt-get update \
    && apt-get install -y --no-install-recommends libatomic1 \
    && rm -rf /var/lib/apt/lists/*
COPY --from=node /usr/local/bin/node /usr/local/bin/node
COPY --from=node /usr/local/lib/node_modules/npm/ /usr/local/lib/node_modules/npm/
RUN ln -s /usr/local/lib/node_modules/npm/bin/npm-cli.js /usr/local/bin/npm

COPY .editorconfig Directory.Build.props ./
COPY Lectory.Server/Lectory.Server.csproj Lectory.Server/
COPY lectory.client/lectory.client.esproj lectory.client/package.json lectory.client/
RUN dotnet restore Lectory.Server/Lectory.Server.csproj

COPY Lectory.Server/ Lectory.Server/
COPY lectory.client/ lectory.client/
ARG BUILD_VERSION=0.0.0-dev
RUN VITE_APP_VERSION="$BUILD_VERSION" dotnet publish Lectory.Server/Lectory.Server.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false /p:Version="$BUILD_VERSION"

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
LABEL org.opencontainers.image.title="Lectory" \
      org.opencontainers.image.licenses="MIT"
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080 LECTORY_MEDIA_ROOT=/media
USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends gosu util-linux ffmpeg \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish/ ./
COPY --chmod=0755 Lectory.Server/docker-entrypoint.sh /usr/local/bin/lectory-entrypoint
ENTRYPOINT ["/usr/local/bin/lectory-entrypoint"]
CMD ["dotnet", "Lectory.Server.dll"]
