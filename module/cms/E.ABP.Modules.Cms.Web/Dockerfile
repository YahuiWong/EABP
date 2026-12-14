FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 19002

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore module/cms/E.ABP.Modules.Cms.Web/E.ABP.Modules.Cms.Web.csproj --configfile NuGet.config
RUN dotnet publish module/cms/E.ABP.Modules.Cms.Web/E.ABP.Modules.Cms.Web.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "E.ABP.Modules.Cms.Web.dll"]
