FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG HTTP_PROXY
ARG HTTPS_PROXY
ENV http_proxy=${HTTP_PROXY}
ENV https_proxy=${HTTPS_PROXY}
WORKDIR /src
COPY GlobalTechDDI.Api/GlobalTechDDI.Api.csproj GlobalTechDDI.Api/
RUN dotnet restore GlobalTechDDI.Api/GlobalTechDDI.Api.csproj
COPY . .
WORKDIR /src/GlobalTechDDI.Api
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "GlobalTechDDI.Api.dll"]
