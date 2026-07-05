# ---- build stage: uses the full SDK to compile and publish ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy just the project file and restore first. This layer is cached and only
# re-runs when dependencies change, so ordinary code edits rebuild fast.
COPY src/PayFlow.Api/PayFlow.Api.csproj src/PayFlow.Api/
RUN dotnet restore src/PayFlow.Api/PayFlow.Api.csproj

# Copy the rest of the source and publish a release build.
COPY . .
RUN dotnet publish src/PayFlow.Api/PayFlow.Api.csproj -c Release -o /app --no-restore

# ---- runtime stage: smaller image with only the ASP.NET Core runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "PayFlow.Api.dll"]
