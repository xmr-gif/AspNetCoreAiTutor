# Multi-stage build for AspNetCoreAiTutor targeting .NET 10 LTS
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project file and restore
COPY ["AspNetCoreAiTutor.csproj", "./"]
RUN dotnet restore "AspNetCoreAiTutor.csproj"

# Copy source code and publish release binary
COPY . .
RUN dotnet publish "AspNetCoreAiTutor.csproj" -c Release -o /app/publish -f net10.0 --no-restore

# Final runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Non-root application user
USER $APP_UID

COPY --from=build /app/publish .

ENV PORT=5000 \
    MCP_TRANSPORT=http \
    ASPNETCORE_URLS=http://+:5000

EXPOSE 5000

ENTRYPOINT ["dotnet", "AspNetCoreAiTutor.dll", "--transport", "http"]
