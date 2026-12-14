FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 19000

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore module/gateway/E.ABP.Modules.Gateway.Web/E.ABP.Modules.Gateway.Web.csproj --configfile NuGet.config
RUN dotnet publish module/gateway/E.ABP.Modules.Gateway.Web/E.ABP.Modules.Gateway.Web.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "E.ABP.Modules.Gateway.Web.dll"]
