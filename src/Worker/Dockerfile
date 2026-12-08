# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:478b9038d187e5b5c29bfa8173ded5d29e864b5ad06102a12106380ee01e2e49 AS build
WORKDIR /src

ARG GH_OWNER
ARG GH_USER
ARG GH_TOKEN

# Add GitHub Packages NuGet source with credentials
RUN dotnet nuget add source https://nuget.pkg.github.com/${GH_OWNER}/index.json \
    --name github \
    --username "${GH_USER}" \
    --password "${GH_TOKEN}" \
    --store-password-in-clear-text

# Copy and restore project file for caching
COPY ./Worker/Worker.csproj ./Worker/
RUN dotnet restore ./Worker/Worker.csproj

# Copy remaining relevant source
COPY ./Worker/ ./Worker/

# Build and publish release
WORKDIR /src/Worker
RUN dotnet publish -c Release -o /out

# Runtime stage
FROM mcr.microsoft.com/dotnet/runtime:10.0-noble-chiseled
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet", "Worker.dll"]