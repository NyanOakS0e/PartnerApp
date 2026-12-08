
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files
COPY ["Eagle.Worker/Eagle.Worker.csproj", "Eagle.Worker/"]
COPY ["Eagle.Contracts/Eagle.Contracts.csproj", "Eagle.Contracts/"]

# Restore dependencies
RUN dotnet restore "Eagle.Worker/Eagle.Worker.csproj"

# Copy source code
COPY . .

# Publish
WORKDIR /src/Eagle.Worker
RUN dotnet publish "Eagle.Worker.csproj" -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Eagle.Worker.dll"]
