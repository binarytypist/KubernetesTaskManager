# Stage 1: Build and publish the .NET 10 application
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY TaskManager.Api.csproj ./
RUN dotnet restore TaskManager.Api.csproj

COPY . ./
RUN dotnet publish TaskManager.Api.csproj -c Release -o /app/publish --no-restore

# Stage 2: Minimal ASP.NET Core runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ARG IMAGE_VERSION=v1
ENV ASPNETCORE_HTTP_PORTS=8080 \
    IMAGE_VERSION=${IMAGE_VERSION}
EXPOSE 8080

COPY --from=build /app/publish ./

# Run as the built-in non-root user provided by .NET container images
USER $APP_UID

ENTRYPOINT ["dotnet", "TaskManager.Api.dll"]
