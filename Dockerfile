FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY . .
RUN dotnet restore src/WordCircuit.Arena.Api/WordCircuit.Arena.Api.csproj
RUN dotnet publish src/WordCircuit.Arena.Api/WordCircuit.Arena.Api.csproj -c Release --no-restore -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish .
ENV ASPNETCORE_URLS=http://+:8080
ENV ARENA_DB=/app/data/arena.db
EXPOSE 8080
VOLUME /app/data
ENTRYPOINT ["dotnet", "WordCircuit.Arena.Api.dll"]
