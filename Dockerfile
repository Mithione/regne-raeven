# syntax=docker/dockerfile:1.7
# Regneræven as a website (Azure Container Apps). Builds src/Regneraeven.Server – the Windows program is not included.
# The data is one SQLite file in /data. Litestream starts first: it restores the file from Azure Blob Storage if it
# is missing, starts the website, and copies every change back to Blob Storage (see src/Regneraeven.Server/litestream.yml).
#
#   docker build -t regneraeven .
#   Without Azure (data is lost when the container stops):
#   docker run -p 8080:8080 --entrypoint dotnet regneraeven Regneraeven.Server.dll

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Restore first (cached as long as the project files don't change).
COPY global.json ./
COPY src/Regneraeven.Core/Regneraeven.Core.csproj src/Regneraeven.Core/
COPY src/Regneraeven.Web/Regneraeven.Web.csproj src/Regneraeven.Web/
COPY src/Regneraeven.Server/Regneraeven.Server.csproj src/Regneraeven.Server/
RUN dotnet restore src/Regneraeven.Server/Regneraeven.Server.csproj
COPY src/Regneraeven.Core/ src/Regneraeven.Core/
COPY src/Regneraeven.Web/ src/Regneraeven.Web/
COPY src/Regneraeven.Server/ src/Regneraeven.Server/
RUN dotnet publish src/Regneraeven.Server/Regneraeven.Server.csproj -c Release -o /app --no-restore -p:UseAppHost=false

# Litestream (static binary, checksum from the release's checksums.txt).
ARG LITESTREAM_VERSION=0.5.18
ADD --checksum=sha256:d3687b9fd0f2e9426bbd3da828429ff3f1dfc5c9b74d54fdf028e4ee510e7dea \
    https://github.com/benbjohnson/litestream/releases/download/v${LITESTREAM_VERSION}/litestream-${LITESTREAM_VERSION}-linux-x86_64.tar.gz /tmp/litestream.tar.gz
RUN mkdir -p /litestream /data && tar -xzf /tmp/litestream.tar.gz -C /litestream && /litestream/litestream version

# Chiseled = no shell or package manager (small, few security updates). "extra" adds ICU and time zones for Danish dates.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    TZ=Europe/Copenhagen \
    ConnectionStrings__Regneraeven="Data Source=/data/regneraeven.db"
COPY --from=build /app .
COPY --from=build /litestream/litestream /usr/local/bin/litestream
COPY src/Regneraeven.Server/litestream.yml /etc/litestream.yml
COPY --from=build --chown=$APP_UID:$APP_UID /data /data
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["litestream", "replicate", "-config", "/etc/litestream.yml"]
