using System.ComponentModel.DataAnnotations;

namespace RealEstate.Common.Messaging;

/// <summary>Where RabbitMQ runs, from the <c>RabbitMq</c> section. Wrong values stop the service at startup.</summary>
public sealed class RabbitMqOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "RabbitMq";

    /// <summary>
    /// Host name. From the Dev Container: <c>host.docker.internal</c>; inside Docker Compose: <c>rabbitmq</c>.
    /// </summary>
    [Required]
    public string Host { get; set; } = "localhost";

    /// <summary>AMQP port.</summary>
    [Range(1, 65535)]
    public int Port { get; set; } = 5672;

    /// <summary>RabbitMQ virtual host.</summary>
    [Required]
    public string VirtualHost { get; set; } = "/";

    /// <summary>User name (Docker Compose creates it from <c>RABBITMQ_USER</c>).</summary>
    [Required]
    public string Username { get; set; } = string.Empty;

    /// <summary>Password (Docker Compose sets it from <c>RABBITMQ_PASSWORD</c>).</summary>
    [Required]
    public string Password { get; set; } = string.Empty;
}
