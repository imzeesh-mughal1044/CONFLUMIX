FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY apps/api/Conflumix.Api.csproj apps/api/
RUN dotnet restore apps/api/Conflumix.Api.csproj
COPY apps/api/ apps/api/
RUN dotnet publish apps/api/Conflumix.Api.csproj -c Release --no-restore -o /publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish ./
ENV ASPNETCORE_ENVIRONMENT=Production
USER $APP_UID
EXPOSE 10000
ENTRYPOINT ["sh", "-c", "exec dotnet Conflumix.Api.dll --urls http://0.0.0.0:${PORT:-10000}"]
