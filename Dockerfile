FROM node:22-bookworm-slim AS frontend-build
WORKDIR /frontend

COPY frontend/package*.json ./
RUN npm ci

COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend-build
WORKDIR /source

COPY . .

RUN dotnet publish src/Kappahl.Api/Kappahl.Api.csproj -c Release -o /publish

COPY --from=frontend-build /frontend/dist/ /publish/wwwroot/

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=backend-build /publish/ ./

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080
ENV Security__UseHttpsRedirection=false

EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "Kappahl.Api.dll"]
