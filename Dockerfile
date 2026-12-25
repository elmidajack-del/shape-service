FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project file first so restore is cached independently
COPY ["./WebApplication3.csproj", "./"]
RUN dotnet restore "./WebApplication3.csproj" --verbosity normal

# Copy the rest of the source tree (respecting .dockerignore)
COPY . .
RUN dotnet publish "./WebApplication3.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

VOLUME ["/app/App_Data"]
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "WebApplication3.dll"]