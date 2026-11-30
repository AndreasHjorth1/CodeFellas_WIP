# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Prosjekt/Prosjekt.csproj", "Prosjekt/"]
COPY ["Prosjekt.ServiceDefaults/Prosjekt.ServiceDefaults.csproj", "Prosjekt.ServiceDefaults/"]
RUN dotnet restore "./Prosjekt/Prosjekt.csproj"
COPY . .
WORKDIR "/src/Prosjekt"
RUN dotnet build "./Prosjekt.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Prosjekt.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final

# Rettighetene settes opp som root. Til slutt byttes det tilbake til app-brukeren ($APP_UID, brukeren «app»).
USER root
WORKDIR /app
COPY --from=publish /app/publish .

# Sikkerhet: app-brukeren skal bare kunne lese og kjøre appen, ikke endre eller bytte ut filer.
# - /app og hjemmemappen /home/app eies av root. Gruppen «app» får lese og kjøre (5), ingen får skrive.
# - Eneste mappe appen kan skrive til, er DataProtection-Keys. Der lagrer ASP.NET Core nøklene
#   som krypterer innloggings-cookies og antiforgery-tokens. Bare app-brukeren har tilgang (700).
RUN chown -R root:$APP_UID /app \
    && chmod -R 550 /app \
    && mkdir -p /home/app/.aspnet/DataProtection-Keys \
    && chown root:$APP_UID /home/app /home/app/.aspnet \
    && chmod 550 /home/app /home/app/.aspnet \
    && chown $APP_UID:$APP_UID /home/app/.aspnet/DataProtection-Keys \
    && chmod 700 /home/app/.aspnet/DataProtection-Keys

USER $APP_UID
ENTRYPOINT ["dotnet", "Prosjekt.dll"]

