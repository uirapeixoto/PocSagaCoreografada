FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Shared/Shared.Contracts/Shared.Contracts.csproj src/Shared/Shared.Contracts/
COPY src/SagaDashboard.Service/SagaDashboard.Infrastructure/SagaDashboard.Infrastructure.csproj src/SagaDashboard.Service/SagaDashboard.Infrastructure/
COPY src/SagaDashboard.Service/SagaDashboard.Api/SagaDashboard.Api.csproj src/SagaDashboard.Service/SagaDashboard.Api/
RUN dotnet restore src/SagaDashboard.Service/SagaDashboard.Api/SagaDashboard.Api.csproj

COPY src/Shared/Shared.Contracts/ src/Shared/Shared.Contracts/
COPY src/SagaDashboard.Service/ src/SagaDashboard.Service/
RUN dotnet publish src/SagaDashboard.Service/SagaDashboard.Api/SagaDashboard.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "SagaDashboard.Api.dll"]
