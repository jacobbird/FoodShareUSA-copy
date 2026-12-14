using System.Net;
using System.Net.Mail;

namespace FoodShareUSA.Api.Services;

public interface IEmailSender
{
    bool IsConfigured { get; }

    Task SendPasswordResetCodeAsync(string email, string resetCode, CancellationToken cancellationToken);
}

public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(configuration["Email:Smtp:Host"])
        && !string.IsNullOrWhiteSpace(configuration["Email:Smtp:From"]);

    public async Task SendPasswordResetCodeAsync(string email, string resetCode, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("Configure Email:Smtp:Host and Email:Smtp:From to send password reset messages.");
        }

        var host = configuration["Email:Smtp:Host"]!;
        var port = configuration.GetValue<int?>("Email:Smtp:Port") ?? 587;
        var userName = configuration["Email:Smtp:UserName"];
        var password = configuration["Email:Smtp:Password"];
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = configuration.GetValue("Email:Smtp:EnableSsl", true),
            Credentials = string.IsNullOrWhiteSpace(userName)
                ? CredentialCache.DefaultNetworkCredentials
                : new NetworkCredential(userName, password)
        };
        using var message = new MailMessage(configuration["Email:Smtp:From"]!, email)
        {
            Subject = "FoodShareUSA password reset",
            Body = $"Your FoodShareUSA password reset code is: {resetCode}",
            IsBodyHtml = false
        };

        await client.SendMailAsync(message, cancellationToken);
    }
}
