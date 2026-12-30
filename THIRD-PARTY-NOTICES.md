# Third-party notices

Doku Files Manager is published under the [MIT License](LICENSE). It uses the components below, which keep their own licenses. This list names the main components. Their packages contain the full license texts and copyright notices, and the packages they depend on.

## Scanner agent (Windows)

| Component | License |
| --- | --- |
| [NAPS2.Sdk](https://github.com/cyanfish/naps2) with NAPS2.Images, NAPS2.Escl, NAPS2.Internals and the Win32 worker, © NAPS2 Contributors | LGPL-2.1-or-later |
| NAPS2.Wia, NAPS2.NTwain, NAPS2.Mdns | MIT |
| NAPS2.PdfSharp, © empira Software GmbH, David Dunscombe | MIT |
| [Makaretu.Dns](https://github.com/richardschneider/net-dns), SharpZipLib, StandardSocketsHttpHandler | MIT |
| GrpcDotNetNamedPipes, Grpc.Core.Api, Serilog, SixLabors.Fonts 1.0, ZXing.Net, SimpleBase | Apache-2.0 |
| Google.Protobuf | BSD-3-Clause |

The agent uses the NAPS2 libraries unchanged, as separate DLL files. You may replace them with your own build of the same version. Their source code is at <https://github.com/cyanfish/naps2>. The setup installs the license text in the folder `licenses`.

## API

| Component | License |
| --- | --- |
| .NET, ASP.NET Core, Entity Framework Core, © .NET Foundation and Contributors | MIT |
| BCrypt.Net-Next, BouncyCastle, Docnet.Core, DocumentFormat.OpenXml, MailKit, MimeKit, Mapster, Otp.NET, SkiaSharp, Swashbuckle | MIT |
| FluentValidation, PdfPig, Serilog, SQLitePCLRaw, [Tesseract](https://github.com/tesseract-ocr/tesseract) and its .NET wrapper | Apache-2.0 |
| [Tesseract language data](https://github.com/tesseract-ocr/tessdata) for English, German and Albanian | Apache-2.0 |
| SQLite | Public domain |

## Web app

| Component | License |
| --- | --- |
| Angular, Bootstrap, ng-bootstrap, ng-select, ng2-pdf-viewer, Popper, qrcode, SimpleBar, zone.js | MIT |
| RxJS, PDF.js | Apache-2.0 |
| Lucide icons | ISC |
| Font Awesome Free: icons / code | CC-BY-4.0 / MIT |
| tslib | 0BSD |
| Roboto and Public Sans, loaded from Google Fonts | SIL Open Font License 1.1 |
