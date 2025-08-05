using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace ECommerceHub.Tests.Shared.Utilities;

/// <summary>
/// Helper class for managing test containers
/// </summary>
public static class TestContainerHelper
{
    /// <summary>
    /// Creates and starts a PostgreSQL test container
    /// </summary>
    public static async Task<PostgreSqlContainer> CreatePostgreSqlContainerAsync()
    {
        var container = new PostgreSqlBuilder()
            .WithImage("postgres:15-alpine")
            .WithDatabase("ecommercehub_test")
            .WithUsername("test_user")
            .WithPassword("test_password")
            .WithPortBinding(0, 5432) // Random host port
            .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(5432))
            .Build();

        await container.StartAsync();
        return container;
    }

    /// <summary>
    /// Creates and starts a RabbitMQ test container
    /// </summary>
    public static async Task<RabbitMqContainer> CreateRabbitMqContainerAsync()
    {
        var container = new RabbitMqBuilder()
            .WithImage("rabbitmq:3-management-alpine")
            .WithUsername("test_user")
            .WithPassword("test_password")
            .WithPortBinding(0, 5672) // Random host port for AMQP
            .WithPortBinding(0, 15672) // Random host port for management UI
            .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(5672))
            .Build();

        await container.StartAsync();
        return container;
    }

    /// <summary>
    /// Gets connection string for PostgreSQL container
    /// </summary>
    public static string GetPostgreSqlConnectionString(PostgreSqlContainer container)
    {
        return container.GetConnectionString();
    }

    /// <summary>
    /// Gets connection string for RabbitMQ container
    /// </summary>
    public static string GetRabbitMqConnectionString(RabbitMqContainer container)
    {
        return $"amqp://test_user:test_password@{container.Hostname}:{container.GetMappedPublicPort(5672)}/";
    }
}