FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY AuthDemo.slnx ./
COPY src/AuthDemo.Api/AuthDemo.Api.csproj src/AuthDemo.Api/
RUN dotnet restore AuthDemo.slnx

COPY src/AuthDemo.Api/ src/AuthDemo.Api/
RUN dotnet publish src/AuthDemo.Api/AuthDemo.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./

EXPOSE 8080
ENTRYPOINT ["dotnet", "AuthDemo.Api.dll"]
