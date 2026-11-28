FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 6060

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["DMS/DMS.csproj", "DMS/"]
RUN dotnet restore "DMS/DMS.csproj"
COPY . .
WORKDIR "/src/DMS"
RUN dotnet publish "DMS.csproj" -c Release -o /app/publish /p:UseAppHost=false


FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DMS.dll"]
