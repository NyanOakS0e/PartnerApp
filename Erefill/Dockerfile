FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 5050

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Erefill/Erefill.csproj", "Erefill/"]
RUN dotnet restore "Erefill/Erefill.csproj"
COPY . .
WORKDIR "/src/Erefill"
RUN dotnet publish "Erefill.csproj" -c Release -o /app/publish /p:UseAppHost=false


FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Erefill.dll"]
