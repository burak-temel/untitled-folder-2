namespace ECommerceHub.Shared.Common.Exceptions;

/// <summary>
/// Exception thrown when validation fails
/// </summary>
public class ValidationException : Exception
{
    public Dictionary<string, string[]> Errors { get; }

    public ValidationException(Dictionary<string, string[]> errors) 
        : base("One or more validation errors occurred.")
    {
        Errors = errors ?? throw new ArgumentNullException(nameof(errors));
    }

    public ValidationException(string propertyName, string error) 
        : this(new Dictionary<string, string[]> { { propertyName, new[] { error } } })
    {
    }

    public ValidationException(string propertyName, string[] errors) 
        : this(new Dictionary<string, string[]> { { propertyName, errors } })
    {
    }
}