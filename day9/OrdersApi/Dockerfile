FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY OrdersApi/OrdersApi.csproj OrdersApi/
RUN dotnet restore OrdersApi/OrdersApi.csproj

COPY OrdersApi/ OrdersApi/
WORKDIR /src/OrdersApi
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

USER $APP_UID

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "OrdersApi.dll"]