using Microsoft.Extensions.Logging;
using Moq;

namespace ECommerceHub.Tests.Shared.Utilities;

/// <summary>
/// Helper methods for creating mock objects
/// </summary>
public static class MockHelpers
{
    /// <summary>
    /// Creates a mock logger
    /// </summary>
    public static Mock<ILogger<T>> CreateMockLogger<T>()
    {
        return new Mock<ILogger<T>>();
    }

    /// <summary>
    /// Verifies that a log message was written at the specified level
    /// </summary>
    public static void VerifyLogMessage<T>(
        Mock<ILogger<T>> mockLogger,
        LogLevel expectedLevel,
        string expectedMessage,
        Times? times = null)
    {
        mockLogger.Verify(
            logger => logger.Log(
                expectedLevel,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(expectedMessage)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times ?? Times.Once);
    }

    /// <summary>
    /// Verifies that an error was logged with exception
    /// </summary>
    public static void VerifyErrorLogged<T>(
        Mock<ILogger<T>> mockLogger,
        string expectedMessage,
        Exception? expectedException = null,
        Times? times = null)
    {
        mockLogger.Verify(
            logger => logger.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(expectedMessage)),
                expectedException,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times ?? Times.Once);
    }

    /// <summary>
    /// Creates a mock repository with basic setup
    /// </summary>
    public static Mock<TRepository> CreateMockRepository<TRepository>()
        where TRepository : class
    {
        var mock = new Mock<TRepository>();
        
        // Setup common repository patterns
        if (typeof(TRepository).Name.Contains("Repository"))
        {
            // Add common setup for repositories if needed
        }
        
        return mock;
    }

    /// <summary>
    /// Creates a mock service with basic setup
    /// </summary>
    public static Mock<TService> CreateMockService<TService>()
        where TService : class
    {
        return new Mock<TService>();
    }

    /// <summary>
    /// Verifies that a method was called with specific parameters
    /// </summary>
    public static void VerifyMethodCalled<T>(
        Mock<T> mock,
        System.Linq.Expressions.Expression<Action<T>> expression,
        Times? times = null)
        where T : class
    {
        mock.Verify(expression, times ?? Times.Once);
    }

    /// <summary>
    /// Verifies that a method was called with specific parameters (async version)
    /// </summary>
    public static void VerifyMethodCalled<T>(
        Mock<T> mock,
        System.Linq.Expressions.Expression<Func<T, Task>> expression,
        Times? times = null)
        where T : class
    {
        mock.Verify(expression, times ?? Times.Once);
    }

    /// <summary>
    /// Sets up a mock to throw an exception
    /// </summary>
    public static void SetupThrows<T>(
        Mock<T> mock,
        System.Linq.Expressions.Expression<Action<T>> expression,
        Exception exception)
        where T : class
    {
        mock.Setup(expression).Throws(exception);
    }

    /// <summary>
    /// Sets up a mock to throw an exception (async version)
    /// </summary>
    public static void SetupThrows<T>(
        Mock<T> mock,
        System.Linq.Expressions.Expression<Func<T, Task>> expression,
        Exception exception)
        where T : class
    {
        mock.Setup(expression).ThrowsAsync(exception);
    }
}