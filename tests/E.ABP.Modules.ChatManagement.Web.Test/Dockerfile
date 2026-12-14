FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy the entire repository
COPY . .

# Restore dependencies
RUN dotnet restore tests/E.ABP.Modules.ChatManagement.Web.Test/E.ABP.Modules.ChatManagement.Web.Test.csproj

# Build test project
RUN dotnet build tests/E.ABP.Modules.ChatManagement.Web.Test/E.ABP.Modules.ChatManagement.Web.Test.csproj -c Release --no-restore

# Publish for running tests
FROM build AS publish
RUN dotnet publish tests/E.ABP.Modules.ChatManagement.Web.Test/E.ABP.Modules.ChatManagement.Web.Test.csproj -c Release -o /app/publish

# Run tests
FROM publish AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Default command runs the tests
ENTRYPOINT ["dotnet", "E.ABP.Modules.ChatManagement.Web.Test.dll", "--logger", "console;verbosity=detailed"]
