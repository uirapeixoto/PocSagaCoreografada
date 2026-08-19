FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Shared/Shared.Contracts/Shared.Contracts.csproj src/Shared/Shared.Contracts/
COPY src/Shared/Shared.Infrastructure/Shared.Infrastructure.csproj src/Shared/Shared.Infrastructure/
COPY src/Shared/Shared.Messaging/Shared.Messaging.csproj src/Shared/Shared.Messaging/
COPY src/SagaDashboard.Service/SagaDashboard.Infrastructure/SagaDashboard.Infrastructure.csproj src/SagaDashboard.Service/SagaDashboard.Infrastructure/
COPY src/SagaDashboard.Service/SagaDashboard.Worker/SagaDashboard.Worker.csproj src/SagaDashboard.Service/SagaDashboard.Worker/
RUN dotnet restore src/SagaDashboard.Service/SagaDashboard.Worker/SagaDashboard.Worker.csproj

COPY src/Shared/ src/Shared/
COPY src/SagaDashboard.Service/ src/SagaDashboard.Service/
RUN dotnet publish src/SagaDashboard.Service/SagaDashboard.Worker/SagaDashboard.Worker.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "SagaDashboard.Worker.dll"]
