FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props .editorconfig ./
COPY src/WedInvite.Web/WedInvite.Web.csproj src/WedInvite.Web/
RUN dotnet restore src/WedInvite.Web/WedInvite.Web.csproj

COPY src/ src/
RUN dotnet publish src/WedInvite.Web/WedInvite.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://0.0.0.0:8080 \
    DOTNET_ENVIRONMENT=Production

# vi-VN date formatting needs the full ICU data, so globalization stays enabled.
COPY --from=build --chown=app:app /app .

# The aspnet image already ships a non-root "app" user.
USER app

EXPOSE 8080

ENTRYPOINT ["dotnet", "WedInvite.Web.dll"]
