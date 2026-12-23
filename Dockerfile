# syntax=docker/dockerfile:1
# Builds, tests and packages Weft. Nothing needs to be installed on the host except Podman (or Docker).

# The web page (src/Weft.Web, Svelte) is built here into dist/. Only this stage needs Node, and nothing but the
# final image uses it, so the page and the .NET build run side by side.
FROM docker.io/library/node:26-alpine AS web
WORKDIR /source/src/Weft.Web
COPY src/Weft.Web/package.json src/Weft.Web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY src/Weft.Web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Restore first so this layer is reused until a project file changes. Debug's packages are fetched too, for the
# code generation step below; Release is restored last because a build uses whichever restore ran last.
COPY src/Directory.Build.props src/Directory.Packages.props src/Weft.slnx src/global.json src/
COPY src/Weft.Contracts/Weft.Contracts.csproj src/Weft.Contracts/
COPY src/Weft.Utilities/Weft.Utilities.csproj src/Weft.Utilities/
COPY src/Weft.ResourceAccess/Weft.ResourceAccess.csproj src/Weft.ResourceAccess/
COPY src/Weft.Accounts/Weft.Accounts.csproj src/Weft.Accounts/
COPY src/Weft.Boards/Weft.Boards.csproj src/Weft.Boards/
COPY src/Weft.Operations/Weft.Operations.csproj src/Weft.Operations/
COPY src/Weft.Core/Weft.Core.csproj src/Weft.Core/
COPY src/Weft.Api/Weft.Api.csproj src/Weft.Api/
COPY src/Weft.Core.Tests/Weft.Core.Tests.csproj src/Weft.Core.Tests/
RUN dotnet restore src/Weft.slnx -p:Configuration=Debug && dotnet restore src/Weft.slnx -p:Configuration=Release

COPY . .
# Wolverine's code for calling the endpoints and handlers is generated from this source and compiled into the Release
# build, which never compiles code while running and ships without Roslyn (see CONTRIBUTING.md). This starts a Debug
# build only far enough to write the code; it doesn't connect to the database.
RUN rm -rf src/Weft.Api/Internal/Generated \
    && dotnet run --project src/Weft.Api -- codegen write \
    && dotnet restore src/Weft.slnx -p:Configuration=Release
RUN dotnet build src/Weft.slnx --configuration Release --no-restore

# podman build --target test .
FROM build AS test
RUN dotnet run --project src/Weft.Core.Tests --configuration Release --no-build

FROM build AS publish
# The release's version (.github/workflows/release.yml), shown in Settings → About; a local build is 0.0.0-dev.
ARG VERSION=0.0.0-dev
# ReadyToRun compiles Weft and its packages ahead of time for this platform, so the code is read from the DLLs
# instead of being compiled into memory at runtime. That needs a runtime identifier, so this builds once more.
RUN dotnet publish src/Weft.Api/Weft.Api.csproj --configuration Release --use-current-runtime --self-contained false \
    -p:PublishReadyToRun=true -p:Version=$VERSION --output /app

# PostgreSQL, for the database Weft runs itself (src/Weft.Api/Database). It comes from PostgreSQL's own apt
# repository, because the base image is Ubuntu 24.04, which only has 16; its key is checked against this checksum.
# The package is installed here and only the server is copied into the image: its dependencies (LLVM for JIT, Perl
# and systemd for the cluster tools) would double the image's size, and Weft uses none of them.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS postgres
ARG POSTGRES_MAJOR=17
ADD --checksum=sha256:0144068502a1eddd2a0280ede10ef607d1ec592ce819940991203941564e8e76 \
    https://www.postgresql.org/media/keys/ACCC4CF8.asc /usr/share/keyrings/postgresql.asc
RUN chmod 644 /usr/share/keyrings/postgresql.asc \
    && . /etc/os-release \
    && echo "deb [signed-by=/usr/share/keyrings/postgresql.asc] https://apt.postgresql.org/pub/repos/apt ${VERSION_CODENAME}-pgdg main" \
        > /etc/apt/sources.list.d/pgdg.list \
    && mkdir -p /etc/postgresql-common/createcluster.d \
    && echo "create_main_cluster = false" > /etc/postgresql-common/createcluster.d/weft.conf \
    && apt-get update \
    && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends "postgresql-${POSTGRES_MAJOR}" \
    && rm -rf "/usr/lib/postgresql/${POSTGRES_MAJOR}/lib/bitcode" "/usr/lib/postgresql/${POSTGRES_MAJOR}/lib/llvmjit"* \
    && mkdir "/usr/lib/postgresql/${POSTGRES_MAJOR}/libpq" \
    && cp -P /usr/lib/*-linux-gnu/libpq.so.5* "/usr/lib/postgresql/${POSTGRES_MAJOR}/libpq/"

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
LABEL org.opencontainers.image.title="Weft" \
      org.opencontainers.image.description="Self-hosted boards for ideas, work and projects, for one person or a team." \
      org.opencontainers.image.licenses="GPL-3.0-only"

# The bundled PostgreSQL, at the paths it was built for, and the libraries it needs that the base image doesn't
# have (readline is for psql, for looking at the database by hand). tini is process 1, so it passes on the stop
# signal to Weft, which stops PostgreSQL cleanly, and reaps anything left behind. No database is made here:
# Weft creates its own in /data on first start.
ARG POSTGRES_MAJOR=17
RUN apt-get update \
    && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
        tini libxml2 libxslt1.1 libldap2 libgssapi-krb5-2 libpam0g libsystemd0 libselinux1 libedit2 \
        liblz4-1 libzstd1 libuuid1 libreadline8t64 \
    && rm -rf /var/lib/apt/lists/*
COPY --from=postgres /usr/lib/postgresql/${POSTGRES_MAJOR}/ /usr/lib/postgresql/${POSTGRES_MAJOR}/
COPY --from=postgres /usr/share/postgresql/${POSTGRES_MAJOR}/ /usr/share/postgresql/${POSTGRES_MAJOR}/
# Its own libpq, which its tools need (Ubuntu's is older).
RUN echo "/usr/lib/postgresql/${POSTGRES_MAJOR}/libpq" > /etc/ld.so.conf.d/postgresql.conf && ldconfig

WORKDIR /app
COPY --from=publish /app ./
# The app serves the page from wwwroot next to it (WebPage.Folder).
COPY --from=web /source/src/Weft.Web/dist/ ./wwwroot/
# Everything Weft keeps lives in /data: the database, sign-in keys, the HTTPS certificate, backups and an
# optional settings.json. It is created with the app's user so a mounted volume is writable, and declared as a
# volume so it survives even when nobody mounts one; give it a named volume so it also survives replacing the
# container.
RUN mkdir -p /data && chown $APP_UID /data
VOLUME ["/data"]
USER $APP_UID
ENV Data__Root=/data \
    Database__Binaries=/usr/lib/postgresql/${POSTGRES_MAJOR}/bin
# Weft sets its own ports (Https:HttpPort and Https:Port), so the image's default is cleared.
ENV ASPNETCORE_HTTP_PORTS=
# Secure out of the box: Weft makes its own certificate. Behind a reverse proxy that handles HTTPS, set
# Https__Mode=Off; to use your own certificate, set Https__Mode=Certificate.
ENV Https__Mode=SelfSigned
EXPOSE 8080 8443
ENTRYPOINT ["tini", "--", "dotnet", "Weft.Api.dll"]
