namespace Eagle.Api.Messaging.Configuration
{
    public class RabbitMqOptions
    {
        public const string SectionName = "RabbitMq"; // section name in appsettings.json
        public string Host { get; set; } = "localhost";

        public int Port { get; set; } = 5672;

        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }

}
