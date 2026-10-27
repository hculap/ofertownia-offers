FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package layer is cached until a project file changes.
COPY global.json nuget.config Directory.Build.props Directory.Packages.props ./
COPY src/Ofertownia.Offers.Api/Ofertownia.Offers.Api.csproj src/Ofertownia.Offers.Api/
COPY src/Ofertownia.Offers/Ofertownia.Offers.csproj src/Ofertownia.Offers/
COPY src/Ofertownia.Offers.Database/Ofertownia.Offers.Database.csproj src/Ofertownia.Offers.Database/
COPY src/Ofertownia.Offers.Contracts/Ofertownia.Offers.Contracts.csproj src/Ofertownia.Offers.Contracts/
RUN dotnet restore src/Ofertownia.Offers.Api/Ofertownia.Offers.Api.csproj

COPY src/ src/
RUN dotnet publish src/Ofertownia.Offers.Api/Ofertownia.Offers.Api.csproj \
    --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=true
WORKDIR /app

COPY --from=build /app/publish ./
COPY seed/ ./seed/

USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Ofertownia.Offers.Api.dll"]
