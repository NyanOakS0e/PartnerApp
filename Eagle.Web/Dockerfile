FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8800

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Eagle.Web/Eagle.Web.csproj", "Eagle.Web/"]
RUN dotnet restore "Eagle.Web/Eagle.Web.csproj"

COPY . .
WORKDIR "/src/Eagle.Web"
RUN dotnet publish "Eagle.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false


FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Eagle.Web.dll"]
