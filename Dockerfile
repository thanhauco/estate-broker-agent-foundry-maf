# Build + run the ASP.NET Core API
#
# Usage:
#   docker build -t realestate-broker-api .
#   docker run -p 8080:8080 -e ASPNETCORE_URLS=http://+:8080 realestate-broker-api

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .
RUN dotnet restore .\RealEstateBroker.sln
RUN dotnet publish .\src\Api\Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Api.dll"]
