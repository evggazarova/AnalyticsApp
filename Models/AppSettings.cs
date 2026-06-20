namespace SalesAnalyticsApp.Models
{
    public class AppSettings
    {
        public string AppName { get; set; } = "Sales Analytics Pro";
        public string Version { get; set; } = "2.0.0";
        public string Environment { get; set; } = "Production";
        public EmailSettings Email { get; set; } = new();
    }

    public class EmailSettings
    {
        public string Sender { get; set; } = "noreply@analytics.com";
        public string Channel { get; set; } = "SMTP";
    }
}