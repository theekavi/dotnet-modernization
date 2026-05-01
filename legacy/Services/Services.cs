// LEGACY: Static service classes are convenient — and untestable.
// Note that everything here is synchronous, sees no interfaces, and
// has no way to substitute a fake during testing.

using System;
using System.Configuration;
using System.IO;
using System.Net.Mail;

namespace LegacyOrderApi.Services
{
    public static class EmailService
    {
        public static void SendConfirmation(string toEmail, int orderId)
        {
            var smtpHost = ConfigurationManager.AppSettings["SmtpHost"];
            var smtpPort = int.Parse(ConfigurationManager.AppSettings["SmtpPort"] ?? "25");

            using (var client = new SmtpClient(smtpHost, smtpPort))
            using (var message = new MailMessage(
                "noreply@example.com", toEmail,
                "Your order #" + orderId,
                "Thank you for your order. Order ID: " + orderId))
            {
                client.Send(message);  // synchronous, can take seconds
            }
        }
    }

    public static class Logger
    {
        // Naive file logger. No rotation, no level filtering, no structure.
        private static readonly object _lock = new object();
        private static readonly string _path =
            ConfigurationManager.AppSettings["LogFile"] ?? "C:\\logs\\app.log";

        public static void Log(string message)
        {
            lock (_lock)
            {
                File.AppendAllText(_path,
                    DateTime.UtcNow.ToString("o") + " " + message + Environment.NewLine);
            }
        }
    }
}
