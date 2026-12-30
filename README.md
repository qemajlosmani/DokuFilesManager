# Doku Files Manager

A document library that runs on your own computer or server. Sort your files into categories, scan paper with a phone or a scanner, and find a document by the words inside it.

![The home page with recent files, categories and the search box](docs/images/desktop-dashboard.png)

**On this page:** [What it does](#what-it-does) · [Screenshots](#screenshots) · [Install](#install) · [First steps](#first-steps) · [Scan with a phone](#scan-with-a-phone) · [Scan with a Windows scanner](#scan-with-a-windows-scanner) · [Help](#help) · [Backup and update](#backup-and-update) · [Security](#security)

## What it does

- **Organize:** categories and subcategories, tags, descriptions and stars.
- **Search inside documents:** the app reads the text in PDFs and pictures, in English, German and Albanian.
- **Scan with a phone:** the app finds the edges of the paper, and you can correct them. Several pages become one PDF.
- **Scan with a scanner:** a small Windows program connects your scanner to the web app.
- **Preview and share:** open PDFs, pictures and text files in the browser, download several files as a ZIP, or send a file by e-mail.
- **Control access:** put people into groups and choose what each group may do and which categories it may open.
- **Sign in safely:** optional two-factor sign-in with an authenticator app.

You can upload PDF, Word, Excel, CSV, text and picture files (JPG, PNG, GIF, WebP, TIFF) of up to 100 MB each.

## Screenshots

All names and documents in the pictures are invented.

### On a computer

| Files in categories | Search by a word inside a document |
| --- | --- |
| ![File list with categories on the left](docs/images/desktop-files.png) | ![Searching for "raincoat" finds a letter from the school](docs/images/desktop-search.png) |
| **PDF preview** | **Rights for a group** |
| ![A PDF opened in the browser](docs/images/desktop-preview.png) | ![Choosing what a group may do](docs/images/desktop-permissions.png) |

### On a phone

| Home | Files | Adjust the edges | Scanned page | PDF preview |
| --- | --- | --- | --- | --- |
| ![Home page on a phone](docs/images/phone-home.png) | ![File list on a phone](docs/images/phone-files.png) | ![Moving the edges of a photographed page](docs/images/phone-scan.png) | ![The straightened page](docs/images/phone-scan-review.png) | ![PDF preview with buttons at the bottom](docs/images/phone-preview.png) |

## Install

You need [Docker](https://docs.docker.com/get-started/get-docker/) on the computer or server that will keep your files. The ready-made images are for 64-bit Intel and AMD processors.

**1.** Make a new folder and save this in it as `docker-compose.yml`:

```yaml
name: doku

services:
  api:
    image: osmaniqemajl/dokufilesmanagerapi:2.2
    restart: unless-stopped
    env_file: .env
    environment:
      ConnectionStrings__DefaultConnection: "Data Source=/app/data/dokufilesmanager.db"
      Storage__BasePath: /app/storage
      Storage__TessDataPath: /app/tessdata
    volumes:
      - database:/app/data
      - files:/app/storage

  web:
    image: osmaniqemajl/dokufiles-web:2.2
    restart: unless-stopped
    depends_on:
      api:
        condition: service_healthy
    ports:
      - "8084:80"

volumes:
  database:
  files:
```

**2.** In the same folder, make a file named `.env` with these two lines:

```
Jwt__SigningKey=replace-this-with-a-long-random-value
App__PublicBaseUrl=http://192.168.1.10:8084
```

The first line is a key that protects the logins. Replace the text after `=` with your own random value of at least 32 characters and keep it secret. On Linux and macOS, `openssl rand -base64 48` creates one. For Windows, there is a command in [.env.example](.env.example).

The second line is the address you will use to open the app. The links in e-mails start with it, for example when somebody forgot their password.

**3.** Open a terminal in the folder and start the app:

```bash
docker compose up -d
```

**4.** Open <http://localhost:8084>. From another device, use the address of the computer instead, for example `http://192.168.1.10:8084`.

To build the app from the source code, choose your own storage folder or set up HTTPS, see [Server guide](docs/deployment.md).

## First steps

1. **Create the administrator.** The first visit asks for an e-mail address, a name and a password. The password needs at least 12 characters with upper case, lower case, a digit and a symbol.
2. **Create categories** with **New Category**, for example *Finance* with *Invoices* and *Taxes* below it.
3. **Add documents** with **Upload** or **Scan**. Reading the text can take a moment. The **OCR** column shows *Completed* when a file can be found by its content.
4. **Set up e-mail** in the settings if you want to invite people or send files.
5. **Make groups** under **Groups** and choose their rights with the key button. New people start in the group *User*, which has no rights until you give it some.
6. **Invite people** under **Users**. They get an e-mail with a link to choose their password.
7. **Turn on two-factor sign-in** in your profile. This is optional, but a good idea for administrators.

## Scan with a phone

1. Open the app in the phone's browser and tap **Scan**.
2. Take a photo, or choose pictures you already have. A flat page on a darker surface with good light works best.
3. Drag the corners if the edges are not right, then tap **Apply**.
4. Choose how the page looks, add more pages if you need them, and tap **Next** to save.

The live camera view needs an address that starts with `https://`, because browsers do not allow it otherwise. Without HTTPS, the app opens the phone's own camera instead. Everything else works the same.

## Scan with a Windows scanner

The **scanner agent** is a small program for the Windows PC that your scanner is connected to. You need it only for scanning with a scanner, not for a phone.

**You need:** 64-bit Windows 10 or 11, administrator rights, and a scanner with a WIA driver. Most scanners have one.

1. Download `DokuScannerSetup.exe` from the [scanner agent downloads](https://github.com/qemajlosmani/dokufiles-scanner-releases/releases/latest).
2. Run it. **The installer is not signed**, so Windows may show a blue SmartScreen warning. If you downloaded the file from the link above, choose **More info**, then **Run anyway**.
3. The setup asks for the **Address of the web app** (version 1.0.0 calls it **API Base URL**). Enter the address you use to open the app, for example `http://192.168.1.10:8084`.
4. In the web app on the same PC, open **My Files**, choose **Scan**, then **Scanner on this PC**.

The agent runs in the background and starts with Windows. To remove it, uninstall **Doku Scanner Extension** in the Windows settings.

## Help

**The page does not open.**
Run `docker compose ps`. Both parts should be running. `docker compose logs api` shows what is wrong. If the signing key is missing or too short, the log says so.

**I forgot the port or it is already in use.**
`docker compose ps` shows it: in `8084->80`, the first number is the port. To change it, edit `8084` in `docker-compose.yml` and run `docker compose up -d` again.

**I cannot sign in.**
Check the e-mail address and the password. After 10 wrong attempts, the account is locked for 15 minutes. **Forgot password?** sends a link, but only if e-mail and `App__PublicBaseUrl` are set up. If the login page comes back each time, check that `Cookie__IsHttps` is not `true` while you open the app with `http://`.

**A document is not found by its text.**
Look at its **OCR** status. If reading failed, open the file's details and try again. Blurred photos and handwriting are often not recognized.

**The app does not find the scanner agent.**
The agent must be installed on the same PC as the browser. Open <http://localhost:5200/api/scanner/status> on that PC. If nothing answers, start the service **Doku Scanner Extension** in Windows *Services*.

**The agent runs, but there is no scanner in the list.**
Switch the scanner on and check that Windows itself can scan with it. Install the manufacturer's driver if not. Then press **Refresh**.

**The scan works, but saving fails.**
The agent probably has the wrong address. Run the setup again and enter the address of the web app.

**The phone does not show a live camera.**
See [Scan with a phone](#scan-with-a-phone): the live view needs HTTPS.

**E-mails do not arrive.**
Check the server, port, user name and password in the settings, and look in the spam folder. The app also needs its own address for the links: set `App__PublicBaseUrl` in `.env` and run `docker compose up -d` again. Without it, **Forgot password?** sends nothing, and `docker compose logs api` shows a warning.

## Backup and update

Your data has two parts: the **database** and the **files**. Back up both, and keep a copy of `.env`.

```bash
docker compose stop api
docker compose cp api:/app/data ./backup-database
docker compose cp api:/app/storage ./backup-files
docker compose start api
```

To update, make a backup first. Then change the version number of both images in `docker-compose.yml` and run:

```bash
docker compose pull
docker compose up -d
```

The app updates its database when it starts. Do not use `docker compose down -v`: it **deletes** the database and the files.

## Security

- Use HTTPS if the app can be reached from outside your home or office network. See [HTTPS](docs/deployment.md#https).
- Keep `.env` private. It holds the signing key and maybe your e-mail password.
- Deleting a file in the app is permanent. Only a backup can bring it back.
- Give each group only the rights and categories it needs.
- Install the scanner agent only on PCs that need it. From version 1.1.0 it accepts requests only from the address of your web app. Update version 1.0.0, because any website opened on that PC could use it.

## More

- [Server guide](docs/deployment.md): build from source, storage folder, existing database, HTTPS and settings
- [Developer guide](docs/development.md): project structure, local setup, migrations and building the scanner agent
- [Report a security problem](SECURITY.md)

## License

Doku Files Manager is free to use, change and share under the [MIT License](LICENSE). It comes without a warranty. The components it uses have their own licenses, see [Third-party notices](THIRD-PARTY-NOTICES.md).
