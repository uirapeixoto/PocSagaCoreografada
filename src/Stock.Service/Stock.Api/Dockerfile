FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Clear NuGet cache to avoid fallback path issues
RUN rm -rf ~/.nuget/packages/* 2>/dev/null || true

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Shared/Shared.Contracts/Shared.Contracts.csproj src/Shared/Shared.Contracts/
COPY src/Shared/Shared.Infrastructure/Shared.Infrastructure.csproj src/Shared/Shared.Infrastructure/
COPY src/Shared/Shared.Messaging/Shared.Messaging.csproj src/Shared/Shared.Messaging/
COPY src/Stock.Service/Stock.Domain/Stock.Domain.csproj src/Stock.Service/Stock.Domain/
COPY src/Stock.Service/Stock.Application/Stock.Application.csproj src/Stock.Service/Stock.Application/
COPY src/Stock.Service/Stock.Infrastructure/Stock.Infrastructure.csproj src/Stock.Service/Stock.Infrastructure/
COPY src/Stock.Service/Stock.Api/Stock.Api.csproj src/Stock.Service/Stock.Api/
RUN dotnet nuget locals all --clear && dotnet restore src/Stock.Service/Stock.Api/Stock.Api.csproj

COPY src/Shared/ src/Shared/
COPY src/Stock.Service/ src/Stock.Service/
RUN dotnet publish src/Stock.Service/Stock.Api/Stock.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Stock.Api.dll"]
