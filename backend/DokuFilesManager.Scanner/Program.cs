using DokuFilesManager.Scanner;
using DokuFilesManager.Scanner.Services;
using Serilog;


try
{
    Log.Information("Scanner service starting...");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseWindowsService();

    // Own changes, for example more addresses of the web app. The setup never touches this file.
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

    builder.Host.UseSerilog((ctx, lc) => lc
        .WriteTo.File(
            path: @"C:\ProgramData\DokuFilesScanner\logs\scanner-.log",
            rollingInterval: RollingInterval.Day));

    builder.WebHost.UseUrls("http://localhost:5200");

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddSingleton<IWiaScannerService, WiaScannerService>();

    builder.Services.AddHttpClient("MainApi")
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback =
            HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    });

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("LocalAngular", policy =>
            policy.SetIsOriginAllowed(origin => OriginGuard.IsAllowed(builder.Configuration, origin))
                  .AllowAnyMethod()
                  .AllowAnyHeader());
    });

    var app = builder.Build();

    app.UseOriginGuard();
    app.UseCors("LocalAngular");
    app.UseAuthorization();
    app.MapControllers();

    Log.Information("Scanner service built successfully, starting web host...");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Scanner service failed to start");
}
finally
{
    Log.CloseAndFlush();
}