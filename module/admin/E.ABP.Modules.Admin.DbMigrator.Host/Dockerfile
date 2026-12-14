FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 19003

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
# Use local NuGet.config which includes Huawei Cloud and Tencent Cloud mirrors
RUN dotnet restore module/admin/E.ABP.Modules.Admin.DbMigrator.Host/E.ABP.Modules.Admin.DbMigrator.Host.csproj --configfile NuGet.config
RUN dotnet publish module/admin/E.ABP.Modules.Admin.DbMigrator.Host/E.ABP.Modules.Admin.DbMigrator.Host.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "E.ABP.Modules.Admin.DbMigrator.Host.dll"]
