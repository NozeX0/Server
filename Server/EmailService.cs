using MimeKit;

using SmtpClient =
    MailKit.Net.Smtp.SmtpClient;

namespace Server
{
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
                "Verification Code";

            message.Body =
                new TextPart("plain")
                {
                    Text =
                        "Your code: " + code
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
                    "dppm kklx dceu xdml");

                client.Send(message);

                client.Disconnect(true);
            }
        }
    }
}