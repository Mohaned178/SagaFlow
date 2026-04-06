# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj files first for layer-cached restore
COPY ["src/Shared/SagaFlow.Contracts/SagaFlow.Contracts.csproj",                                           "src/Shared/SagaFlow.Contracts/"]
COPY ["src/Services/OrderService/SagaFlow.OrderService.Domain/SagaFlow.OrderService.Domain.csproj",         "src/Services/OrderService/SagaFlow.OrderService.Domain/"]
COPY ["src/Services/OrderService/SagaFlow.OrderService.Application/SagaFlow.OrderService.Application.csproj", "src/Services/OrderService/SagaFlow.OrderService.Application/"]
COPY ["src/Services/OrderService/SagaFlow.OrderService.Infrastructure/SagaFlow.OrderService.Infrastructure.csproj", "src/Services/OrderService/SagaFlow.OrderService.Infrastructure/"]
COPY ["src/Services/OrderService/SagaFlow.OrderService.API/SagaFlow.OrderService.API.csproj",               "src/Services/OrderService/SagaFlow.OrderService.API/"]

RUN dotnet restore "src/Services/OrderService/SagaFlow.OrderService.API/SagaFlow.OrderService.API.csproj"

# Copy all source and build
COPY . .
RUN dotnet build "src/Services/OrderService/SagaFlow.OrderService.API/SagaFlow.OrderService.API.csproj" \
    -c Release -o /app/build --no-restore

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "src/Services/OrderService/SagaFlow.OrderService.API/SagaFlow.OrderService.API.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false --no-restore

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "SagaFlow.OrderService.API.dll"]
