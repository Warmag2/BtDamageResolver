FROM mcr.microsoft.com/dotnet/runtime:10.0-alpine AS base
RUN apk add --no-cache krb5-libs
WORKDIR /app

FROM resolversdk:latest AS build
WORKDIR /build
COPY ["Directory.Build.props", "."]
COPY ["BtDamageResolver/src/", "src/"]
WORKDIR "/build/src/BtDamageResolver.Server"
RUN dotnet publish "BtDamageResolver.Server.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --chown=app:app --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "Faemiyah.BtDamageResolver.Server.dll"]
