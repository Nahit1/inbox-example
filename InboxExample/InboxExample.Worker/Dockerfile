FROM mcr.microsoft.com/dotnet/runtime:10.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["InboxExample.Worker/InboxExample.Worker.csproj", "InboxExample.Worker/"]
COPY ["InboxExample.Infrastructure/InboxExample.Infrastructure.csproj", "InboxExample.Infrastructure/"]
RUN dotnet restore "InboxExample.Worker/InboxExample.Worker.csproj"
COPY . .
WORKDIR "/src/InboxExample.Worker"
RUN dotnet publish "./InboxExample.Worker.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "InboxExample.Worker.dll"]
