FROM mcr.microsoft.com/dotnet/runtime:10.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["InboxExample.StockConsumer/InboxExample.StockConsumer.csproj", "InboxExample.StockConsumer/"]
COPY ["InboxExample.Infrastructure/InboxExample.Infrastructure.csproj", "InboxExample.Infrastructure/"]
COPY ["InboxExample.Contracts/InboxExample.Contracts.csproj", "InboxExample.Contracts/"]
RUN dotnet restore "InboxExample.StockConsumer/InboxExample.StockConsumer.csproj"
COPY . .
WORKDIR "/src/InboxExample.StockConsumer"
RUN dotnet publish "./InboxExample.StockConsumer.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "InboxExample.StockConsumer.dll"]
