FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 7070

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Eagle.Api/Eagle.Api.csproj", "Eagle.Api/"]
RUN dotnet restore "Eagle.Api/Eagle.Api.csproj"
COPY . .
WORKDIR "/src/Eagle.Api"
RUN dotnet publish "Eagle.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false


FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Eagle.Api.dll"]
