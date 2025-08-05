using ECommerceHub.Shared.Domain.ValueObjects;

namespace ECommerceHub.OrderService.Domain.ValueObjects;

/// <summary>
/// Value object representing a postal address
/// </summary>
public sealed class Address : ValueObject
{
    public string Street { get; }
    public string City { get; }
    public string State { get; }
    public string PostalCode { get; }
    public string Country { get; }
    public string? Street2 { get; }

    public Address(string street, string city, string state, string postalCode, string country, string? street2 = null)
    {
        if (string.IsNullOrWhiteSpace(street))
            throw new ArgumentException("Street cannot be empty", nameof(street));

        if (string.IsNullOrWhiteSpace(city))
            throw new ArgumentException("City cannot be empty", nameof(city));

        if (string.IsNullOrWhiteSpace(state))
            throw new ArgumentException("State cannot be empty", nameof(state));

        if (string.IsNullOrWhiteSpace(postalCode))
            throw new ArgumentException("Postal code cannot be empty", nameof(postalCode));

        if (string.IsNullOrWhiteSpace(country))
            throw new ArgumentException("Country cannot be empty", nameof(country));

        Street = street.Trim();
        City = city.Trim();
        State = state.Trim();
        PostalCode = postalCode.Trim();
        Country = country.Trim();
        Street2 = street2?.Trim();
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Street;
        yield return City;
        yield return State;
        yield return PostalCode;
        yield return Country;
        yield return Street2;
    }

    public override string ToString()
    {
        var address = $"{Street}";
        
        if (!string.IsNullOrWhiteSpace(Street2))
        {
            address += $", {Street2}";
        }
        
        address += $", {City}, {State} {PostalCode}, {Country}";
        
        return address;
    }

    /// <summary>
    /// Returns a formatted address for display purposes
    /// </summary>
    public string ToFormattedString()
    {
        var lines = new List<string> { Street };
        
        if (!string.IsNullOrWhiteSpace(Street2))
        {
            lines.Add(Street2);
        }
        
        lines.Add($"{City}, {State} {PostalCode}");
        lines.Add(Country);
        
        return string.Join(Environment.NewLine, lines);
    }
}