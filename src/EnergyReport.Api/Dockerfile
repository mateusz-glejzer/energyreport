FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY EnergyReport.sln .
COPY src/EnergyReport.Contracts/EnergyReport.Contracts.csproj src/EnergyReport.Contracts/
COPY src/EnergyReport.Messaging/EnergyReport.Messaging.csproj src/EnergyReport.Messaging/
COPY src/EnergyReport.Api/EnergyReport.Api.csproj src/EnergyReport.Api/
RUN dotnet restore src/EnergyReport.Api/EnergyReport.Api.csproj

COPY src/EnergyReport.Contracts/ src/EnergyReport.Contracts/
COPY src/EnergyReport.Messaging/ src/EnergyReport.Messaging/
COPY src/EnergyReport.Api/ src/EnergyReport.Api/
RUN dotnet publish src/EnergyReport.Api/EnergyReport.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "EnergyReport.Api.dll"]
