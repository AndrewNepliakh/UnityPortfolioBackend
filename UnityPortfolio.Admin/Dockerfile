
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY UnityPortfolio.Core/UnityPortfolio.Core.csproj UnityPortfolio.Core/
COPY UnityPortfolio.Admin/UnityPortfolio.Admin.csproj UnityPortfolio.Admin/

RUN dotnet restore UnityPortfolio.Admin/UnityPortfolio.Admin.csproj

COPY . .

RUN dotnet publish UnityPortfolio.Admin/UnityPortfolio.Admin.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "UnityPortfolio.Admin.dll"]
