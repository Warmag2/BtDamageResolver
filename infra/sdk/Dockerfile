FROM faemiyahsdk:latest AS base
WORKDIR /app

FROM base AS build
WORKDIR /build
COPY ["Directory.Build.props", "."]
COPY ["BtDamageResolver/src/", "src/"]
COPY ["infra/sdk/", "."]
WORKDIR "/build/src/BtDamageResolver.Api"
RUN dotnet build "BtDamageResolver.Api.csproj" -c Release
RUN dotnet pack "BtDamageResolver.Api.csproj" -c Release -o /build/customnugets

FROM base AS final
WORKDIR /build
COPY ["infra/sdk/", "."]
COPY --from=build ["/build/customnugets/*.nupkg", "customnugets/"]
