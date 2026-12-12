
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY UnityPortfolio.Core/UnityPortfolio.Core.csproj UnityPortfolio.Core/
COPY UnityPortfolio.Infrastructure/UnityPortfolio.Infrastructure.csproj UnityPortfolio.Infrastructure/
COPY UnityPortfolio.Api/UnityPortfolio.Api.csproj UnityPortfolio.Api/

RUN dotnet restore UnityPortfolio.Api/UnityPortfolio.Api.csproj

COPY . .

RUN dotnet publish UnityPortfolio.Api/UnityPortfolio.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "UnityPortfolio.Api.dll"]

