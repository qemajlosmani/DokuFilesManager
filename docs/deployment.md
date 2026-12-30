# Server guide

For the quick installation with ready-made images, see the [README](../README.md#install).

## Build from the source code

On Windows, run `start.bat`. It creates `.env` with a new signing key, builds the images and starts everything.

On other systems:

```bash
cp .env.example .env        # then fill in at least Jwt__SigningKey
docker compose up -d --build
```

Open <http://localhost:8084>. The first visit asks for the administrator account.

Useful commands:

```bash
docker compose logs -f api          # what the API is doing
docker compose up -d --build        # after an update
docker compose down                 # stop (the data stays)
docker compose down -v              # stop and DELETE the database and files
```

## Settings

All settings and secrets come from `.env`. [.env.example](../.env.example) lists them.

- Each line is the name of a setting with `__` between the levels. `Email__Password` is `Password` in the section `Email` of `appsettings.json`.
- Real environment variables win over `.env`.
- E-mail settings that an administrator changes in the app are kept in the database and win over `.env`.
- No password or key belongs in the code or in `appsettings.json`. Git ignores `.env`.

`WEB_PORT` and `STORAGE_PATH` are used by the `docker-compose.yml` in this repository.

## Where the data is

The database is in the Docker volume `doku_database`. Uploaded files are in the volume `doku_files`, or in the folder set as `STORAGE_PATH`. On Linux that folder must belong to user 1654:

```bash
sudo chown -R 1654:1654 /srv/doku
```

Backup of the database:

```bash
docker compose stop api
docker compose cp api:/app/data ./backup
docker compose start api
```

Back up the uploaded files as well. The database does not contain them.

## Take over an existing database

Make a copy of the old database first. Starting the new version updates it.

```bash
docker compose up -d --build
docker compose stop api
docker compose cp ./old/dokufilesmanager.db api:/app/data/dokufilesmanager.db
docker compose run --rm --user root --entrypoint chown api -R 1654:1654 /app/data
docker compose start api
```

Set `STORAGE_PATH` to the folder with the old files. If the old database holds another storage path, correct it in the app under Settings > Storage: `/app/storage`.

## Build and publish your own images

This is useful for a NAS or a server that should not build the app itself. Replace `yourname` and the version:

```bash
docker build --platform linux/amd64 -t yourname/dokufilesmanagerapi:2.2 -f backend/DokuFilesManager.API/Dockerfile backend
docker build --platform linux/amd64 -t yourname/dokufiles-web:2.2 frontend
docker push yourname/dokufilesmanagerapi:2.2
docker push yourname/dokufiles-web:2.2
```

On the server, use the compose file from the [README](../README.md#install) with these image names. To keep the data in normal folders, replace the volume names with paths, for example `/srv/doku/data:/app/data` and `/srv/doku/files:/app/storage`. Do not run two versions of the app on the same database.

## HTTPS

On a phone the live camera view only works with `https://`, which is a rule of the browsers. Without it, the scan page uses the phone's own camera app instead.

For HTTPS, put a proxy with a certificate (for example Caddy, Traefik or a NAS) in front of port 8084. Then set in `.env`:

```
Cookie__IsHttps=true
App__PublicBaseUrl=https://doku.example.com
```
