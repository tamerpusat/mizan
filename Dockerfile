# syntax=docker/dockerfile:1

# Every application becomes an image of its own: docker build --target ledger .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /mizan
ARG APPS="Gateway/Mizan.Gateway Ledger/Mizan.Ledger.Api Notifications/Mizan.Notifications Risk/Mizan.Risk Banking/Mizan.Banking TestBank/Mizan.TestBank"

# Packages change rarely and code often, so they are restored in a layer of their own.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY --parents src/**/*.csproj ./
RUN for app in $APPS; do dotnet restore "src/$app" || exit; done

# All of them in one go, because they share the building blocks.
COPY .editorconfig ./
COPY src src
RUN for app in $APPS; do \
      dotnet publish "src/$app" --no-restore --configuration Release --output "/apps/$app" || exit; done

# This image has no shell and no package manager, and runs as a user without privileges.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS runtime
WORKDIR /app
EXPOSE 8080

FROM runtime AS ledger
COPY --from=build /apps/Ledger/Mizan.Ledger.Api .
ENTRYPOINT ["dotnet", "Mizan.Ledger.Api.dll"]

FROM runtime AS notifications
COPY --from=build /apps/Notifications/Mizan.Notifications .
ENTRYPOINT ["dotnet", "Mizan.Notifications.dll"]

FROM runtime AS risk
COPY --from=build /apps/Risk/Mizan.Risk .
ENTRYPOINT ["dotnet", "Mizan.Risk.dll"]

FROM runtime AS banking
COPY --from=build /apps/Banking/Mizan.Banking .
ENTRYPOINT ["dotnet", "Mizan.Banking.dll"]

# A stand-in for a real bank. It is no part of the product.
FROM runtime AS test-bank
COPY --from=build /apps/TestBank/Mizan.TestBank .
ENTRYPOINT ["dotnet", "Mizan.TestBank.dll"]

FROM runtime AS gateway
COPY --from=build /apps/Gateway/Mizan.Gateway .
ENTRYPOINT ["dotnet", "Mizan.Gateway.dll"]
