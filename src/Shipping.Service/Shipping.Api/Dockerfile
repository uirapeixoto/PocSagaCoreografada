FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Clear NuGet cache to avoid fallback path issues
RUN rm -rf ~/.nuget/packages/* 2>/dev/null || true

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Shared/Shared.Contracts/Shared.Contracts.csproj src/Shared/Shared.Contracts/
COPY src/Shared/Shared.Infrastructure/Shared.Infrastructure.csproj src/Shared/Shared.Infrastructure/
COPY src/Shared/Shared.Messaging/Shared.Messaging.csproj src/Shared/Shared.Messaging/
COPY src/Shipping.Service/Shipping.Domain/Shipping.Domain.csproj src/Shipping.Service/Shipping.Domain/
COPY src/Shipping.Service/Shipping.Application/Shipping.Application.csproj src/Shipping.Service/Shipping.Application/
COPY src/Shipping.Service/Shipping.Infrastructure/Shipping.Infrastructure.csproj src/Shipping.Service/Shipping.Infrastructure/
COPY src/Shipping.Service/Shipping.Api/Shipping.Api.csproj src/Shipping.Service/Shipping.Api/
RUN dotnet nuget locals all --clear && dotnet restore src/Shipping.Service/Shipping.Api/Shipping.Api.csproj

COPY src/Shared/ src/Shared/
COPY src/Shipping.Service/ src/Shipping.Service/
RUN dotnet publish src/Shipping.Service/Shipping.Api/Shipping.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Shipping.Api.dll"]
