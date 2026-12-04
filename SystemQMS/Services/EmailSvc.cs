using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using SystemQMS.Services.Interface;

namespace SystemQMS.Services
{
    public class EmailSvc : IEmailSvc
    {
        private readonly IConfiguration _configuration;

        public EmailSvc(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(
            string to,
            string subject,
            string body)
        {
            var senderEmail = _configuration["SendMailsGoogle:senderMail"];
            var senderPassword = _configuration["SendMailsGoogle:passwordSender"];
            if (string.IsNullOrWhiteSpace(senderEmail) ||
                string.IsNullOrWhiteSpace(senderPassword))
            {
                throw new InvalidOperationException(
                    "Email sender credentials are not configured. Set SendMailsGoogle:senderMail and SendMailsGoogle:passwordSender.");
            }

            var email = new MimeMessage();

            email.From.Add(new MailboxAddress(
                "SystemQMS",
                senderEmail
            ));

            email.To.Add(MailboxAddress.Parse(to));
            email.Subject = subject;

            email.Body = new TextPart("html")
            {
                Text = body
            };

            using var smtp = new SmtpClient();

            await smtp.ConnectAsync(
                _configuration["SendMailsGoogle:smtpServer"],
                int.Parse(_configuration["SendMailsGoogle:portNum"]),
                SecureSocketOptions.StartTls
            );

            await smtp.AuthenticateAsync(
                senderEmail,
                senderPassword
            );

            await smtp.SendAsync(email);

            await smtp.DisconnectAsync(true);
        }
    }
}
