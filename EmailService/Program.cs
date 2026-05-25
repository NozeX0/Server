using MailKit.Net.Smtp;
using MimeKit;
using System.Net.Mail;

class EmailService
{
    public static void SendCode(
        string toEmail,
        string code)
    {
        MimeMessage message =
            new MimeMessage();

        message.From.Add(
            new MailboxAddress(
                "Chat Server",
                "nikita.luceno@gmail.com"));

        message.To.Add(
            new MailboxAddress(
                "User",
                toEmail));

        message.Subject =
            "Verification code";

        message.Body =
            new TextPart("plain")
            {
                Text =
                    "Your verification code: " +
                    code
            };

        using (SmtpClient client =
            new SmtpClient())
        {
            client.Connect(
                "smtp.gmail.com",
                587,
                false);

            client.Authenticate(
                "nikita.luceno@gmail.com",
                "fbpm ajxn qqrg qkbd");

            client.Send(message);

            client.Disconnect(true);
        }
    }
}