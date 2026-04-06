# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Shared/SagaFlow.Contracts/SagaFlow.Contracts.csproj",                                                     "src/Shared/SagaFlow.Contracts/"]
COPY ["src/Services/ShippingService/SagaFlow.ShippingService.Domain/SagaFlow.ShippingService.Domain.csproj",           "src/Services/ShippingService/SagaFlow.ShippingService.Domain/"]
COPY ["src/Services/ShippingService/SagaFlow.ShippingService.Application/SagaFlow.ShippingService.Application.csproj", "src/Services/ShippingService/SagaFlow.ShippingService.Application/"]
COPY ["src/Services/ShippingService/SagaFlow.ShippingService.Infrastructure/SagaFlow.ShippingService.Infrastructure.csproj", "src/Services/ShippingService/SagaFlow.ShippingService.Infrastructure/"]
COPY ["src/Services/ShippingService/SagaFlow.ShippingService.API/SagaFlow.ShippingService.API.csproj",                 "src/Services/ShippingService/SagaFlow.ShippingService.API/"]

RUN dotnet restore "src/Services/ShippingService/SagaFlow.ShippingService.API/SagaFlow.ShippingService.API.csproj"

COPY . .
RUN dotnet build "src/Services/ShippingService/SagaFlow.ShippingService.API/SagaFlow.ShippingService.API.csproj" \
    -c Release -o /app/build --no-restore

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "src/Services/ShippingService/SagaFlow.ShippingService.API/SagaFlow.ShippingService.API.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false --no-restore

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "SagaFlow.ShippingService.API.dll"]
