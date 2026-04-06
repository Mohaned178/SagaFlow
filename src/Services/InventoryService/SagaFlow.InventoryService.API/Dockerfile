# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Shared/SagaFlow.Contracts/SagaFlow.Contracts.csproj",                                                       "src/Shared/SagaFlow.Contracts/"]
COPY ["src/Services/InventoryService/SagaFlow.InventoryService.Domain/SagaFlow.InventoryService.Domain.csproj",         "src/Services/InventoryService/SagaFlow.InventoryService.Domain/"]
COPY ["src/Services/InventoryService/SagaFlow.InventoryService.Application/SagaFlow.InventoryService.Application.csproj", "src/Services/InventoryService/SagaFlow.InventoryService.Application/"]
COPY ["src/Services/InventoryService/SagaFlow.InventoryService.Infrastructure/SagaFlow.InventoryService.Infrastructure.csproj", "src/Services/InventoryService/SagaFlow.InventoryService.Infrastructure/"]
COPY ["src/Services/InventoryService/SagaFlow.InventoryService.API/SagaFlow.InventoryService.API.csproj",               "src/Services/InventoryService/SagaFlow.InventoryService.API/"]

RUN dotnet restore "src/Services/InventoryService/SagaFlow.InventoryService.API/SagaFlow.InventoryService.API.csproj"

COPY . .
RUN dotnet build "src/Services/InventoryService/SagaFlow.InventoryService.API/SagaFlow.InventoryService.API.csproj" \
    -c Release -o /app/build --no-restore

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "src/Services/InventoryService/SagaFlow.InventoryService.API/SagaFlow.InventoryService.API.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false --no-restore

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "SagaFlow.InventoryService.API.dll"]
