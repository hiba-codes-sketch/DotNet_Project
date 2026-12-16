# ---------- Stage 1: build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ShopEase/ShopEase.csproj ShopEase/
RUN dotnet restore ShopEase/ShopEase.csproj
COPY ShopEase/ ShopEase/
RUN dotnet publish ShopEase/ShopEase.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: run
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "ShopEase.dll"]
