FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Shared/Shared.Contracts/Shared.Contracts.csproj src/Shared/Shared.Contracts/
COPY src/Shared/Shared.Infrastructure/Shared.Infrastructure.csproj src/Shared/Shared.Infrastructure/
COPY src/Shared/Shared.Messaging/Shared.Messaging.csproj src/Shared/Shared.Messaging/
COPY src/Shipping.Service/Shipping.Domain/Shipping.Domain.csproj src/Shipping.Service/Shipping.Domain/
COPY src/Shipping.Service/Shipping.Application/Shipping.Application.csproj src/Shipping.Service/Shipping.Application/
COPY src/Shipping.Service/Shipping.Infrastructure/Shipping.Infrastructure.csproj src/Shipping.Service/Shipping.Infrastructure/
COPY src/Shipping.Service/Shipping.Worker/Shipping.Worker.csproj src/Shipping.Service/Shipping.Worker/
RUN dotnet restore src/Shipping.Service/Shipping.Worker/Shipping.Worker.csproj

COPY src/Shared/ src/Shared/
COPY src/Shipping.Service/ src/Shipping.Service/
RUN dotnet publish src/Shipping.Service/Shipping.Worker/Shipping.Worker.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "Shipping.Worker.dll"]
