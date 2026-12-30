using DokuFilesManager.Application.Abstraction;
using DokuFilesManager.Contracts.Exceptions;
using DokuFilesManager.Contracts.Email;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Reflection;

namespace DokuFilesManager.Application.Email;

public interface IEmailService
{
    Task SendEmail(string toEmail, string subject, string htmlBody, CancellationToken ct = default);
    Task SendAdvancedEmail(List<string> to, List<string>? cc, List<string>? bcc, string subject, string htmlBody, List<EmailAttachment>? attachments = null, CancellationToken ct = default);
    Task SendTemplateEmail(string toEmail, string subject, string templateName, Dictionary<string, string> variables, CancellationToken ct = default);
    Task SendActivationEmail(string toEmail, string? displayName, string activationToken, string origin, CancellationToken ct = default);
    Task SendPasswordResetEmail(string toEmail, string? displayName, string resetToken, string origin, CancellationToken ct = default);
}

public class EmailService : IEmailService
{
    private readonly EmailOptions _fallback;
    private readonly IAppSettingsService _appSettings;
    private static readonly Assembly _assembly = typeof(EmailService).Assembly;
    private const string TemplateNamespace = "DokuFilesManager.Application.Email.Templates";

    public EmailService(IOptions<EmailOptions> fallbackOptions, IAppSettingsService appSettings)
    {
        _fallback = fallbackOptions.Value;
        _appSettings = appSettings;
    }

    public async Task SendEmail(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
    {
        var opts = await ResolveSettings(ct);
        EnsureEnabled(opts);

        var mime = BuildMimeMessage(toEmail, displayName: null, subject, htmlBody, opts);
        await Transmit(mime, opts, ct);
    }
    public async Task SendAdvancedEmail(List<string> to, List<string>? cc, List<string>? bcc, string subject, string htmlBody, List<EmailAttachment>? attachments = null, CancellationToken ct = default)
    {
        var opts = await ResolveSettings(ct);
        EnsureEnabled(opts);

        var mail = new MimeMessage();
        mail.From.Add(new MailboxAddress(opts.FromName, opts.FromEmail));

        foreach (var address in to)
            mail.To.Add(MailboxAddress.Parse(address));

        if (cc != null)
            foreach (var address in cc)
                mail.Cc.Add(MailboxAddress.Parse(address));

        if (bcc != null)
            foreach (var address in bcc)
                mail.Bcc.Add(MailboxAddress.Parse(address));

        mail.Subject = subject;

        var builder = new BodyBuilder { HtmlBody = htmlBody };

        if (attachments != null)
            foreach (var attachment in attachments)
                await builder.Attachments.AddAsync(attachment.FileName, attachment.Stream, ct);

        mail.Body = builder.ToMessageBody();

        await Transmit(mail, opts, ct);
    }
    public async Task SendTemplateEmail(string toEmail, string subject, string templateName, Dictionary<string, string> variables, CancellationToken ct = default)
    {
        var opts = await ResolveSettings(ct);
        EnsureEnabled(opts);

        variables.TryAdd("YEAR", DateTime.UtcNow.Year.ToString());

        var html = await LoadTemplate(templateName, variables);
        var mime = BuildMimeMessage(toEmail, displayName: null, subject, html, opts);
        await Transmit(mime, opts, ct);
    }
    public async Task SendActivationEmail(string toEmail, string? displayName, string activationToken, string origin, CancellationToken ct = default)
    {
        var opts = await ResolveSettings(ct);
        EnsureEnabled(opts);

        var actionUrl = $"{origin.TrimEnd('/')}/account/activate?token={Uri.EscapeDataString(activationToken)}";

        var variables = new Dictionary<string, string>
        {
            ["DISPLAY_NAME"] = displayName ?? toEmail,
            ["ACTION_URL"] = actionUrl,
            ["TOKEN"] = activationToken,
            ["YEAR"] = DateTime.UtcNow.Year.ToString(),
        };

        var html = await LoadTemplate("activation", variables);
        var mime = BuildMimeMessage(toEmail, displayName, "Activate Your Account", html, opts);
        await Transmit(mime, opts, ct);
    }
    public async Task SendPasswordResetEmail(string toEmail, string? displayName, string resetToken, string origin, CancellationToken ct = default)
    {
        var opts = await ResolveSettings(ct);
        EnsureEnabled(opts);

        var actionUrl = $"{origin.TrimEnd('/')}/account/reset-password" +
                        $"?token={Uri.EscapeDataString(resetToken)}" +
                        $"&email={Uri.EscapeDataString(toEmail)}";

        var variables = new Dictionary<string, string>
        {
            ["DISPLAY_NAME"] = displayName ?? toEmail,
            ["ACTION_URL"] = actionUrl,
            ["TOKEN"] = resetToken,
            ["YEAR"] = DateTime.UtcNow.Year.ToString(),
        };

        var html = await LoadTemplate("password-reset", variables);
        var mime = BuildMimeMessage(toEmail, displayName, "Reset Your Password", html, opts);
        await Transmit(mime, opts, ct);
    }
    private async Task<EmailOptions> ResolveSettings(CancellationToken ct)
    {
        async Task<string> Str(string key, string fallback)
        {
            var v = await _appSettings.GetValue(key, ct);
            return string.IsNullOrWhiteSpace(v) ? fallback : v.Trim();
        }

        async Task<bool> Bool(string key, bool fallback)
        {
            var v = await _appSettings.GetValue(key, ct);
            if (string.IsNullOrWhiteSpace(v)) return fallback;
            return bool.TryParse(v, out var b) ? b : fallback;
        }

        async Task<int> Int(string key, int fallback)
        {
            var v = await _appSettings.GetValue(key, ct);
            if (string.IsNullOrWhiteSpace(v)) return fallback;
            return int.TryParse(v, out var i) ? i : fallback;
        }

        return new EmailOptions
        {
            Enabled = await Bool("email.enabled", _fallback.Enabled),
            SmtpHost = await Str("email.smtpHost", _fallback.SmtpHost),
            SmtpPort = await Int("email.smtpPort", _fallback.SmtpPort),
            UseSsl = await Bool("email.useSsl", _fallback.UseSsl),
            FromEmail = await Str("email.fromAddress", _fallback.FromEmail),
            FromName = await Str("email.fromName", _fallback.FromName),
            Username = await Str("email.username", _fallback.Username),
            Password = await Str("email.password", _fallback.Password),
        };
    }
    private static async Task<string> LoadTemplate(string templateName, Dictionary<string, string> variables)
    {
        var resourceName = $"{TemplateNamespace}.{templateName}.html";

        var stream = _assembly.GetManifestResourceStream(resourceName)
            ?? throw new AppException(
                $"Email template '{templateName}' not found. " +
                $"Expected embedded resource: {resourceName}. " +
                $"Make sure the file exists under Email/Templates/ and is marked as EmbeddedResource in the csproj.");

        string html;
        await using (stream)
        using (var reader = new StreamReader(stream))
            html = await reader.ReadToEndAsync();

        foreach (var (key, value) in variables)
            html = html.Replace($"{{{{{key}}}}}", value, StringComparison.Ordinal);

        return html;
    }
    private static MimeMessage BuildMimeMessage(string toEmail, string? displayName, string subject, string htmlBody, EmailOptions opts)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(opts.FromName, opts.FromEmail));
        message.To.Add(new MailboxAddress(displayName ?? toEmail, toEmail));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();
        return message;
    }
    private static void EnsureEnabled(EmailOptions opts)
    {
        if (!opts.Enabled)
            throw new AppException("Email sending is turned off in the settings.");
    }
    private static async Task Transmit(MimeMessage message, EmailOptions opts, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(opts.SmtpHost))
            throw new AppException(
                "Email sending failed: SMTP host is not configured. " +
                "Set 'email.smtpHost' in the settings or Email__* in the .env file.");

        if (opts.SmtpPort <= 0)
            throw new AppException(
                "Email sending failed: SMTP port is not configured. " +
                "Set 'email.smtpPort' in the settings or Email__* in the .env file.");

        if (string.IsNullOrWhiteSpace(opts.FromEmail))
            throw new AppException(
                "Email sending failed: sender address is not configured. " +
                "Set 'email.fromAddress' in the settings or Email__* in the .env file.");

        var socketOptions = opts.SmtpPort switch
        {
            465 => SecureSocketOptions.SslOnConnect,
            587 => SecureSocketOptions.StartTls,
            25 => SecureSocketOptions.Auto,
            _ => opts.UseSsl ? SecureSocketOptions.Auto : SecureSocketOptions.None
        };

        using var client = new SmtpClient();

        try
        {
            await client.ConnectAsync(opts.SmtpHost, opts.SmtpPort, socketOptions, ct);
        }
        catch (Exception ex)
        {
            throw new AppException(
                $"Email sending failed: could not connect to SMTP server '{opts.SmtpHost}:{opts.SmtpPort}' " +
                $"using {socketOptions}. Inner error: {ex.Message}", ex);
        }

        if (!string.IsNullOrWhiteSpace(opts.Username) && !string.IsNullOrWhiteSpace(opts.Password))
        {
            try
            {
                await client.AuthenticateAsync(opts.Username, opts.Password, ct);
            }
            catch (Exception ex)
            {
                throw new AppException(
                    $"Email sending failed: the SMTP server rejected the username or password. " +
                    $"Check 'email.username' and 'email.password' in the settings. Inner error: {ex.Message}", ex);
            }
        }

        await client.SendAsync(new SendRequest(message), ct);
        await client.DisconnectAsync(true, ct);
    }
}