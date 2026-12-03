FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS base
WORKDIR /app

FROM resolversdk:latest AS build
WORKDIR /build
COPY ["Directory.Build.props", "."]
COPY ["BtDamageResolverClient/src/", "src/"]
WORKDIR "/build/src/BtDamageResolver.Client"
RUN dotnet publish "BtDamageResolver.Client.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --chown=app:app --from=build /app/publish .
RUN mkdir -p /app/dpkeys && chown app:app /app/dpkeys
USER app
ENTRYPOINT ["dotnet", "Faemiyah.BtDamageResolver.Client.dll"]
