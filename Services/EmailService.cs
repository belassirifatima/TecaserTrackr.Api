using SendGrid;
using SendGrid.Helpers.Mail;
using TecaserTrackr.Api.Services.Exceptions;

namespace TecaserTrackr.Api.Services;

public class EmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendPasswordResetEmail(string toEmail, string userName, string resetLink)
    {
        var apiKey = _config["SendGrid:ApiKey"];
        var client = new SendGridClient(apiKey);
        var from = new EmailAddress("no-reply@tecasertrackr.com", "TecaserTrackr Support");
        var subject = "Réinitialisation de votre mot de passe";
        var to = new EmailAddress(toEmail, userName);
        var htmlContent = $@" 
            <h2>Réinitialisation de mot de passe</h2> 
            <p>Bonjour {userName},</p> 
            <p>Vous avez demandé à réinitialiser votre mot de passe. Cliquez sur le lien ci-dessous :</p> 
            <p><a href='{resetLink}' target='_blank'>Réinitialiser mon mot de passe</a></p> 
            <p>Ce lien expirera dans 30 minutes pour des raisons de sécurité.</p>";
        var msg = MailHelper.CreateSingleEmail(from, to, subject, "", htmlContent);
        var response = await client.SendEmailAsync(msg);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Échec de l'envoi de l'email de réinitialisation à {Email}.", toEmail);
            throw new EmailSendException("Échec de l'envoi de l'email de réinitialisation.");
        }
        _logger.LogInformation("Email de réinitialisation envoyé à {Email}.", toEmail);
    }

    public async Task SendWelcomeEmail(string toEmail, string userName, string tempPassword)
    {
        var apiKey = _config["SendGrid:ApiKey"];
        var client = new SendGridClient(apiKey);
        var from = new EmailAddress("no-reply@tecasertrackr.com", "TecaserTrackr Support");
        var subject = "Bienvenue sur TecaserTrackr";
        var to = new EmailAddress(toEmail, userName);
        var htmlContent = $@" 
            <h2>Bienvenue sur TecaserTrackr</h2> 
            <p>Bonjour {userName},</p> 
            <p>Votre compte a été créé. Voici votre mot de passe temporaire :</p> 
            <p><strong>{tempPassword}</strong></p> 
            <p>Connectez-vous et changez votre mot de passe dès que possible.</p>";
        var msg = MailHelper.CreateSingleEmail(from, to, subject, "", htmlContent);
        var response = await client.SendEmailAsync(msg);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Échec de l'envoi de l'email de bienvenue à {Email}.", toEmail);
            throw new EmailSendException("Échec de l'envoi de l'email de bienvenue.");
        }
        _logger.LogInformation("Email de bienvenue envoyé à {Email}.", toEmail);
    }
}