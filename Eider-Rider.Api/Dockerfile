FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Eider-Rider.Api/Eider-Rider.Api.csproj", "Eider-Rider.Api/"]
RUN dotnet restore "Eider-Rider.Api/Eider-Rider.Api.csproj"
COPY . .
WORKDIR "/src/Eider-Rider.Api"
RUN dotnet build "./Eider-Rider.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Eider-Rider.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Eider-Rider.Api.dll"]
