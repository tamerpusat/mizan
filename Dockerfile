FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /mizan

# Packages change rarely and code often, so they are restored in a layer of their own.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Mizan.Api/Mizan.Api.csproj src/Mizan.Api/
COPY src/Mizan.Application/Mizan.Application.csproj src/Mizan.Application/
COPY src/Mizan.Domain/Mizan.Domain.csproj src/Mizan.Domain/
COPY src/Mizan.Infrastructure/Mizan.Infrastructure.csproj src/Mizan.Infrastructure/
COPY src/Mizan.Persistence/Mizan.Persistence.csproj src/Mizan.Persistence/
COPY src/Mizan.SharedKernel/Mizan.SharedKernel.csproj src/Mizan.SharedKernel/
RUN dotnet restore src/Mizan.Api

COPY .editorconfig ./
COPY src src
RUN dotnet publish src/Mizan.Api --no-restore --configuration Release --output /app

# This image has no shell and no package manager, and runs as a user without privileges.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Mizan.Api.dll"]
