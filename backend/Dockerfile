FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5000

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["BookingSystem.API/BookingSystem.API.csproj", "BookingSystem.API/"]
RUN dotnet restore "BookingSystem.API/BookingSystem.API.csproj"
COPY . .
WORKDIR "/src/BookingSystem.API"
RUN dotnet build "BookingSystem.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "BookingSystem.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "BookingSystem.API.dll"]