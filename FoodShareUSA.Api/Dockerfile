FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY FoodShareUSA.Api/FoodShareUSA.Api.csproj FoodShareUSA.Api/
WORKDIR /src/FoodShareUSA.Api
RUN dotnet restore FoodShareUSA.Api.csproj
COPY FoodShareUSA.Api/. ./
RUN dotnet publish FoodShareUSA.Api.csproj --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish ./
USER $APP_UID
ENTRYPOINT ["dotnet", "FoodShareUSA.Api.dll"]
