FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY ["src/TodoApp.Domain/TodoApp.Domain.csproj", "src/TodoApp.Domain/"]
COPY ["src/TodoApp.Application/TodoApp.Application.csproj", "src/TodoApp.Application/"]
COPY ["src/TodoApp.Infrastructure/TodoApp.Infrastructure.csproj", "src/TodoApp.Infrastructure/"]
COPY ["src/TodoApp.WebApi/TodoApp.WebApi.csproj", "src/TodoApp.WebApi/"]

RUN dotnet restore "src/TodoApp.WebApi/TodoApp.WebApi.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/src/TodoApp.WebApi"
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Create non-root user
RUN useradd --create-home --no-log-init appuser && chown -R appuser /app
USER appuser

ENTRYPOINT ["dotnet", "TodoApp.WebApi.dll"]
