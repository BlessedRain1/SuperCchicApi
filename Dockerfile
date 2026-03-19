FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copier les fichiers projet pour restaurer les dependances
COPY SuperCchic_Server/SuperCchic_Server.csproj SuperCchic_Server/
COPY SuperCChic_Shared/SuperCChic_Shared.csproj SuperCChic_Shared/
RUN dotnet restore SuperCchic_Server/SuperCchic_Server.csproj

# Copier tout le code source et publier
COPY SuperCchic_Server/ SuperCchic_Server/
COPY SuperCChic_Shared/ SuperCChic_Shared/
RUN dotnet publish SuperCchic_Server/SuperCchic_Server.csproj -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet", "SuperCchic_Server.dll"]
