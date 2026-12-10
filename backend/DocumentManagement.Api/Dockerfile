FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY DocumentManagement.Api.csproj ./
RUN dotnet restore DocumentManagement.Api.csproj
COPY . .
RUN dotnet publish DocumentManagement.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
USER $APP_UID
ENTRYPOINT ["dotnet", "DocumentManagement.Api.dll"]