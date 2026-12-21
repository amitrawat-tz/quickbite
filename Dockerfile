FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package layer is cached until a project file changes.
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/QuickBite.Domain/QuickBite.Domain.csproj src/QuickBite.Domain/
COPY src/QuickBite.Application/QuickBite.Application.csproj src/QuickBite.Application/
COPY src/QuickBite.Infrastructure/QuickBite.Infrastructure.csproj src/QuickBite.Infrastructure/
COPY src/QuickBite.Api/QuickBite.Api.csproj src/QuickBite.Api/
RUN dotnet restore src/QuickBite.Api/QuickBite.Api.csproj

COPY src/ src/
RUN dotnet publish src/QuickBite.Api/QuickBite.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "QuickBite.Api.dll"]
