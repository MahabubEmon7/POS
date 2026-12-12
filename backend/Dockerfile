FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files first for better layer caching
COPY POS.slnx ./
COPY src/POS.Domain/POS.Domain.csproj src/POS.Domain/
COPY src/POS.Application/POS.Application.csproj src/POS.Application/
COPY src/POS.Infrastructure/POS.Infrastructure.csproj src/POS.Infrastructure/
COPY src/POS.API/POS.API.csproj src/POS.API/

RUN dotnet restore src/POS.API/POS.API.csproj

# Copy full source and publish
COPY src/ src/
RUN dotnet publish src/POS.API/POS.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "POS.API.dll"]
