FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Clear NuGet cache to avoid fallback path issues
RUN rm -rf ~/.nuget/packages/* 2>/dev/null || true

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Shared/Shared.Contracts/Shared.Contracts.csproj src/Shared/Shared.Contracts/
COPY src/Shared/Shared.Infrastructure/Shared.Infrastructure.csproj src/Shared/Shared.Infrastructure/
COPY src/Shared/Shared.Messaging/Shared.Messaging.csproj src/Shared/Shared.Messaging/
COPY src/Payment.Service/Payment.Domain/Payment.Domain.csproj src/Payment.Service/Payment.Domain/
COPY src/Payment.Service/Payment.Application/Payment.Application.csproj src/Payment.Service/Payment.Application/
COPY src/Payment.Service/Payment.Infrastructure/Payment.Infrastructure.csproj src/Payment.Service/Payment.Infrastructure/
COPY src/Payment.Service/Payment.Api/Payment.Api.csproj src/Payment.Service/Payment.Api/
RUN dotnet nuget locals all --clear && dotnet restore src/Payment.Service/Payment.Api/Payment.Api.csproj

COPY src/Shared/ src/Shared/
COPY src/Payment.Service/ src/Payment.Service/
RUN dotnet publish src/Payment.Service/Payment.Api/Payment.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Payment.Api.dll"]
