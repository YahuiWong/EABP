ARG RUNTIME_IMAGE=mcr.microsoft.com/dotnet/aspnet:10.0
FROM ${RUNTIME_IMAGE} AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY . .
RUN mkdir -p /root/.nuget/NuGet
COPY tools/compose/nuget/NuGet.Config /root/.nuget/NuGet/NuGet.Config
WORKDIR "/src/module/admin/E.ABP.Modules.Admin.Web"
RUN for attempt in 1 2 3; do \
      dotnet restore "E.ABP.Modules.Admin.Web.csproj" --configfile /root/.nuget/NuGet/NuGet.Config --ignore-failed-sources && break; \
      if [ "$attempt" -eq 3 ]; then exit 1; fi; \
      sleep 5; \
    done
RUN dotnet build "E.ABP.Modules.Admin.Web.csproj" -c $BUILD_CONFIGURATION -o /app/build --no-restore

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "E.ABP.Modules.Admin.Web.csproj" -c $BUILD_CONFIGURATION -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
USER root
WORKDIR /app
COPY --from=publish /app/publish .
RUN sed -i 's|http://ports.ubuntu.com|https://mirrors.aliyun.com|g' /etc/apt/sources.list.d/ubuntu.sources 2>/dev/null || true \
    && sed -i 's|http://archive.ubuntu.com|https://mirrors.aliyun.com|g' /etc/apt/sources.list 2>/dev/null || true \
    && apt-get update \
    && apt-get install -y --no-install-recommends libldap2 libsasl2-2 \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /app/wwwroot/file /app/wwwroot/image /app/wwwroot/excel /app/wwwroot/temp /app/wwwroot/thumbnail \
    && chown -R $APP_UID /app/wwwroot
USER $APP_UID
ENTRYPOINT ["dotnet", "E.ABP.Modules.Admin.Web.dll"]
