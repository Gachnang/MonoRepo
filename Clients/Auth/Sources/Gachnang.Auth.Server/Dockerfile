# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/aspnet:9.0-alpine AS base
# Timezone setting
ENV TZ=Europe/Zurich
RUN ln -snf /usr/share/zoneinfo/$TZ /etc/localtime && echo $TZ > /etc/timezone
USER $APP_UID
WORKDIR /app

# This stage is used to build the service project 
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:9.0-alpine AS build
ARG TARGETARCH
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Copy code as link to leverage docker cache => Even better when only copying needed files
COPY --link . .
# !==> SERVER_NAME argument is the only thing which should change per dockerfile and should be name of the module
ARG SERVER_NAME=Gachnang.Auth.Server
ENV SERVER_NAME=$SERVER_NAME
# restore as distinct layers for better caching
RUN dotnet restore "./Clients/Auth/Sources/$SERVER_NAME/$SERVER_NAME.csproj" -p:Configuration=$BUILD_CONFIGURATION -a $TARGETARCH
# UseAppHost=false to not add native executable / self-contained
RUN dotnet publish "./Clients/Auth/Sources/$SERVER_NAME/$SERVER_NAME.csproj" --no-restore -c $BUILD_CONFIGURATION -o /app/publish --arch $TARGETARCH /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
# !==> SERVER_NAME argument is the only thing which should change per dockerfile and should be name of the module
ARG SERVER_NAME=Gachnang.Auth.Server
ARG VERSION=0.0.0
ENV \
    SERVER_NAME=$SERVER_NAME \
    VERSION=$VERSION \
    # Set ASP.NET Core settings, see https://learn.microsoft.com/en-us/dotnet/core/compatibility/containers/8.0/aspnet-port
    # Running as a non-root user requires the use of a non-privileged port
    ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_HTTPS_PORTS=8081 \
    # Apps built using the older WebHost.CreateDefaultBuilder() API won't respect the new ASPNETCORE_HTTP_PORTS instead they will continue to use ASPNETCORE_URLS
    ASPNETCORE_URLS=http://*:8080;https://*:8081
HEALTHCHECK --interval=30s --timeout=30s --start-period=0s --start-interval=5s --retries=3 CMD curl --silent --fail http://localhost:8080/health || exit 1
EXPOSE 8080/tcp
EXPOSE 8081/tcp
# Create entrypoint
RUN echo '#!/bin/sh' > ./entrypoint.sh && \
    echo 'set -e' >> ./entrypoint.sh && \
    echo 'echo "Running $SERVER_NAME on version $VERSION"' >> ./entrypoint.sh && \
    echo 'exec dotnet "$SERVER_NAME.dll"' >> ./entrypoint.sh && \
    chmod +x ./entrypoint.sh
ENTRYPOINT ["./entrypoint.sh"]
# Copy the build app, last step because of caching
COPY --from=build /app/publish .