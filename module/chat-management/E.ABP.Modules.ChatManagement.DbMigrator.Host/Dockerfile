FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 19006

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore module/chat-management/E.ABP.Modules.ChatManagement.DbMigrator.Host/E.ABP.Modules.ChatManagement.DbMigrator.Host.csproj --configfile NuGet.config
RUN dotnet publish module/chat-management/E.ABP.Modules.ChatManagement.DbMigrator.Host/E.ABP.Modules.ChatManagement.DbMigrator.Host.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "E.ABP.Modules.ChatManagement.DbMigrator.Host.dll"]
