﻿FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
ENV NUGET_PACKAGES=/.nuget/packages
WORKDIR /src
COPY ["Eider-Rider.Api/Eider-Rider.Api.csproj", "Eider-Rider.Api/"]
COPY ["Eider-Rider.Core/Eider-Rider.Core.csproj", "Eider-Rider.Core/"]
COPY ["Eider-Rider.Core.Auth/Eider-Rider.Core.Auth.csproj", "Eider-Rider.Core.Auth/"]
COPY ["Eider-Rider.Core.Common/Eider-Rider.Core.Common.csproj", "Eider-Rider.Core.Common/"]
COPY ["Eider-Rider.Persistence/Eider-Rider.Persistence.csproj", "Eider-Rider.Persistence/"]
RUN dotnet restore "Eider-Rider.Api/Eider-Rider.Api.csproj"
COPY . .
WORKDIR "/src/Eider-Rider.Api"

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Eider-Rider.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Eider-Rider.Api.dll"]
