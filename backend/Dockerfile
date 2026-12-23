# ===== Base image =====
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-alpine3.25 AS base
WORKDIR /app
EXPOSE 5000

# ===== Build image =====
FROM mcr.microsoft.com/dotnet/sdk:10.0.405-alpine3.25 AS build
WORKDIR /src

# Copy solution, build configuration, and project files (for better caching)
COPY Invoiceez.slnx global.json Directory.Build.props Directory.Packages.props ./
COPY Api/Api.csproj Api/
COPY Api/packages.lock.json Api/
COPY Logic/Logic.csproj Logic/
COPY Logic/packages.lock.json Logic/

# Restore dependencies
RUN dotnet restore Api/Api.csproj --locked-mode

# Copy the rest of the source
COPY . .

# Publish the app
RUN dotnet publish Api/Api.csproj -c Release -o /app/publish --no-restore

# ===== Final image =====
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
COPY entrypoint.sh .
RUN chmod +x entrypoint.sh && \
    addgroup -g 1000 invoiceez && \
    adduser -u 1000 -G invoiceez -D invoiceez && \
    apk add --no-cache icu-data-full icu-libs netcat-openbsd
USER invoiceez

ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

ENTRYPOINT ["./entrypoint.sh"]
