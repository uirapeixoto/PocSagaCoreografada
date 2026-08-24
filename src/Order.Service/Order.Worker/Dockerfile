FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Clear NuGet cache to avoid fallback path issues
RUN rm -rf ~/.nuget/packages/* 2>/dev/null || true

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Shared/Shared.Contracts/Shared.Contracts.csproj src/Shared/Shared.Contracts/
COPY src/Shared/Shared.Infrastructure/Shared.Infrastructure.csproj src/Shared/Shared.Infrastructure/
COPY src/Shared/Shared.Messaging/Shared.Messaging.csproj src/Shared/Shared.Messaging/
COPY src/Order.Service/Order.Domain/Order.Domain.csproj src/Order.Service/Order.Domain/
COPY src/Order.Service/Order.Application/Order.Application.csproj src/Order.Service/Order.Application/
COPY src/Order.Service/Order.Infrastructure/Order.Infrastructure.csproj src/Order.Service/Order.Infrastructure/
COPY src/Order.Service/Order.Worker/Order.Worker.csproj src/Order.Service/Order.Worker/
RUN dotnet nuget locals all --clear && dotnet restore src/Order.Service/Order.Worker/Order.Worker.csproj

COPY src/Shared/ src/Shared/
COPY src/Order.Service/ src/Order.Service/
RUN dotnet publish src/Order.Service/Order.Worker/Order.Worker.csproj -c Release -o /app
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "Order.Worker.dll"]
