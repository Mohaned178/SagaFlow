# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Shared/SagaFlow.Contracts/SagaFlow.Contracts.csproj",                                                   "src/Shared/SagaFlow.Contracts/"]
COPY ["src/Services/PaymentService/SagaFlow.PaymentService.Domain/SagaFlow.PaymentService.Domain.csproj",           "src/Services/PaymentService/SagaFlow.PaymentService.Domain/"]
COPY ["src/Services/PaymentService/SagaFlow.PaymentService.Application/SagaFlow.PaymentService.Application.csproj", "src/Services/PaymentService/SagaFlow.PaymentService.Application/"]
COPY ["src/Services/PaymentService/SagaFlow.PaymentService.Infrastructure/SagaFlow.PaymentService.Infrastructure.csproj", "src/Services/PaymentService/SagaFlow.PaymentService.Infrastructure/"]
COPY ["src/Services/PaymentService/SagaFlow.PaymentService.API/SagaFlow.PaymentService.API.csproj",                 "src/Services/PaymentService/SagaFlow.PaymentService.API/"]

RUN dotnet restore "src/Services/PaymentService/SagaFlow.PaymentService.API/SagaFlow.PaymentService.API.csproj"

COPY . .
RUN dotnet build "src/Services/PaymentService/SagaFlow.PaymentService.API/SagaFlow.PaymentService.API.csproj" \
    -c Release -o /app/build --no-restore

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "src/Services/PaymentService/SagaFlow.PaymentService.API/SagaFlow.PaymentService.API.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false --no-restore

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "SagaFlow.PaymentService.API.dll"]
