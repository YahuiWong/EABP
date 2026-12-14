FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore module/cms-site/E.ABP.Modules.Cms.Site.Web/E.ABP.Modules.Cms.Site.Web.csproj --configfile NuGet.config
RUN dotnet publish module/cms-site/E.ABP.Modules.Cms.Site.Web/E.ABP.Modules.Cms.Site.Web.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 19005
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "E.ABP.Modules.Cms.Site.Web.dll"]
