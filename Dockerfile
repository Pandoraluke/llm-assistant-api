# Build stage: restore and publish the API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/LlmAssistant.Api/LlmAssistant.Api.csproj src/LlmAssistant.Api/
RUN dotnet restore src/LlmAssistant.Api/LlmAssistant.Api.csproj

COPY src/ src/
RUN dotnet publish src/LlmAssistant.Api/LlmAssistant.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage: small image with only the ASP.NET runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Run as the non-root user that the .NET images provide
USER $APP_UID

ENTRYPOINT ["dotnet", "LlmAssistant.Api.dll"]
