using DokuFilesManager.API;
using DokuFilesManager.API.Background;
using DokuFilesManager.API.Middlewares;
using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Application.Auth;
using DokuFilesManager.Application.Email;
using DokuFilesManager.Application.Extensions;
using DokuFilesManager.Application.Mappings;
using DokuFilesManager.Application.Mfa;
using DokuFilesManager.Application.Services;
using DokuFilesManager.Contracts.Email;
using DokuFilesManager.Contracts.Storage;
using DokuFilesManager.Domain.Entities.Users;
using DokuFilesManager.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;
using System.Net;
using System.Text;
using System.Threading.Channels;

DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);

// Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("System", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .WriteTo.Console(restrictedToMinimumLevel: Serilog.Events.LogEventLevel.Warning)
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection("Storage"));

var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();

if (Encoding.UTF8.GetByteCount(jwtOptions.SigningKey ?? string.Empty) < 32)
    throw new InvalidOperationException(
        "Jwt__SigningKey is missing or shorter than 32 characters. " +
        "Copy .env.example to .env and set a long random value.");

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

// SQLite creates the database file, but not the folder it is in.
var databaseFolder = Path.GetDirectoryName(Path.GetFullPath(new SqliteConnectionStringBuilder(connectionString).DataSource));
if (!string.IsNullOrEmpty(databaseFolder))
    Directory.CreateDirectory(databaseFolder);

builder.Services.AddDbContext<DataContext>((sp, options) =>
{
    var interceptor = sp.GetRequiredService<AuditInterceptor>();
    options.UseSqlite(connectionString)
           .AddInterceptors(interceptor);
}, ServiceLifetime.Scoped);

builder.Services.AddMapsterConfig();

builder.Services.AddScoped<ITextExtractionService, TextExtractionService>();
builder.Services.AddHostedService<ExtractionWorker>();
builder.Services.AddHostedService<ExtractionRetryJob>();

builder.Services.AddScoped<ICategoryAccessHelper, CategoryAccessHelper>();

// DI registrations
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IUserContext, UserContext>();
builder.Services.AddScoped<AuditInterceptor>();
builder.Services.AddScoped<PasswordHasher<User>>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IMfaService, MfaService>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IPermissionsService, PermissionsService>();
builder.Services.AddScoped<IStorageService, StorageService>();
builder.Services.AddScoped<ICategoriesService, CategoriesService>();
builder.Services.AddScoped<IFilesService, FilesService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();

builder.Services.AddSingleton(Channel.CreateUnbounded<int>(new UnboundedChannelOptions
{
    SingleReader = true,
    SingleWriter = false
}));

builder.Services.AddMemoryCache();
builder.Services.AddScoped<IAppSettingsService, AppSettingsService>();

builder.Services.AddControllers();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var firstError = context.ModelState
            .Where(e => e.Value?.Errors.Count > 0)
            .SelectMany(e => e.Value!.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault() ?? "Validation failed.";

        var response = ErrorHandlingMiddleware.CreateError(
            "Validation Error",
            firstError,
            (int)HttpStatusCode.BadRequest);

        return new BadRequestObjectResult(response);
    };
});

// Auth
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidAudience = jwtOptions.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();
builder.Services.AddRateLimits();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "DokuFilesManager API", Version = "v1" });

    c.MapType<IFormFile>(() => new OpenApiSchema
    {
        Type = JsonSchemaType.String,
        Format = "binary"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT here using the format: **Bearer &lt;token&gt;**"
    });

    c.AddSecurityRequirement((document) => new OpenApiSecurityRequirement()
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});


// nginx sits in front of the API and passes on the address and scheme that the browser used.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Cors:AllowedOrigins is only needed when the web app runs on another address than the API.
builder.Services.AddCors(options =>
{
    options.AddPolicy("SpaCors", policy =>
    {
        policy
            .SetIsOriginAllowed(origin => WebOrigin.IsAllowedOrigin(origin, builder.Configuration))
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(opts =>
    {
        opts.SwaggerEndpoint("/swagger/v1/swagger.json", "DokuFilesManager API v1");
        opts.DisplayRequestDuration();
        opts.DefaultModelsExpandDepth(-1);
    });
}

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseCors("SpaCors");
if (app.Environment.IsDevelopment())
    app.UseHttpsRedirection(); // in production the proxy in front of the app handles HTTPS
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

using (var scope = app.Services.CreateScope())
{
    try
    {
        scope.ServiceProvider.GetRequiredService<DataContext>().Database.Migrate();
    }
    catch (Exception ex)
    {
        Log.Fatal(ex, "The database could not be created or updated.");
        throw;
    }
}

app.Run();
