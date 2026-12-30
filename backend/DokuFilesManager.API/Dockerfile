FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Only the project files first, so packages are not downloaded again on every change
COPY DokuFilesManager.API/DokuFilesManager.API.csproj                       DokuFilesManager.API/
COPY DokuFilesManager.Application/DokuFilesManager.Application.csproj       DokuFilesManager.Application/
COPY DokuFilesManager.Contracts/DokuFilesManager.Contracts.csproj           DokuFilesManager.Contracts/
COPY DokuFilesManager.Domain/DokuFilesManager.Domain.csproj                 DokuFilesManager.Domain/
COPY DokuFilesManager.Infrastructure/DokuFilesManager.Infrastructure.csproj DokuFilesManager.Infrastructure/
RUN dotnet restore DokuFilesManager.API/DokuFilesManager.API.csproj

COPY . .
RUN dotnet publish DokuFilesManager.API/DokuFilesManager.API.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false


FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

RUN apt-get update \
 && apt-get install -y --no-install-recommends curl tesseract-ocr tesseract-ocr-eng tesseract-ocr-deu tesseract-ocr-sqi \
 && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

# The Tesseract package for .NET looks for the libraries under these names
RUN set -e; \
    lib() { find /usr/lib /lib -name "$1" | sort | head -n 1; }; \
    mkdir -p x64 data storage; \
    ln -sf "$(lib 'liblept*.so.?')"    x64/libleptonica-1.82.0.so; \
    ln -sf "$(lib 'libtesseract.so.5')" x64/libtesseract50.so; \
    ln -sf "$(lib 'libdl.so.2')"        libdl.so; \
    test -e x64/libleptonica-1.82.0.so -a -e x64/libtesseract50.so -a -e libdl.so; \
    ln -s "$(dirname "$(find /usr/share -name eng.traineddata | head -n 1)")" tessdata; \
    chown -R $APP_UID:$APP_UID data storage

USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

HEALTHCHECK --interval=10s --timeout=5s --start-period=60s \
    CMD curl -fsS http://localhost:8080/api/health || exit 1

ENTRYPOINT ["dotnet", "DokuFilesManager.API.dll"]
