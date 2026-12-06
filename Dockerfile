# Сборка: публикуется только веб-проект, тесты в образ не попадают.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Сначала зависимости — слой restore кешируется, пока не меняется csproj.
COPY nuget.config ascending-dispersion-game.csproj ./
RUN dotnet restore ascending-dispersion-game.csproj

COPY . .
RUN dotnet publish ascending-dispersion-game.csproj -c Release -o /app/publish --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
# Базовый образ слушает только HTTP на 8080 и работает от непривилегированного пользователя app.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "ascending-dispersion-game.dll"]
