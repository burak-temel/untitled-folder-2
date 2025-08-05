using ECommerceHub.NotificationService.Domain.Enums;

namespace ECommerceHub.NotificationService.Domain.ValueObjects;

/// <summary>
/// Represents a notification address (email, phone, device token, etc.)
/// </summary>
public class NotificationAddress : IEquatable<NotificationAddress>
{
    /// <summary>
    /// The notification channel
    /// </summary>
    public NotificationChannel Channel { get; }

    /// <summary>
    /// The address value (email, phone number, device token, etc.)
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Whether the address is verified
    /// </summary>
    public bool IsVerified { get; }

    /// <summary>
    /// When the address was last verified
    /// </summary>
    public DateTime? LastVerifiedAt { get; }

    public NotificationAddress(NotificationChannel channel, string value, bool isVerified = false, DateTime? lastVerifiedAt = null)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Address value cannot be empty", nameof(value));

        ValidateAddress(channel, value);

        Channel = channel;
        Value = value.Trim();
        IsVerified = isVerified;
        LastVerifiedAt = lastVerifiedAt;
    }

    private static void ValidateAddress(NotificationChannel channel, string value)
    {
        switch (channel)
        {
            case NotificationChannel.Email:
                if (!IsValidEmail(value))
                    throw new ArgumentException($"Invalid email address: {value}");
                break;
            case NotificationChannel.SMS:
                if (!IsValidPhoneNumber(value))
                    throw new ArgumentException($"Invalid phone number: {value}");
                break;
            case NotificationChannel.Push:
                if (string.IsNullOrWhiteSpace(value) || value.Length < 10)
                    throw new ArgumentException($"Invalid device token: {value}");
                break;
            case NotificationChannel.Webhook:
                if (!IsValidUrl(value))
                    throw new ArgumentException($"Invalid webhook URL: {value}");
                break;
        }
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsValidPhoneNumber(string phoneNumber)
    {
        // Basic phone number validation - starts with + and contains only digits and spaces
        var cleaned = phoneNumber.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
        return cleaned.StartsWith("+") && cleaned.Length >= 10 && cleaned.Skip(1).All(char.IsDigit);
    }

    private static bool IsValidUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var result) &&
               (result.Scheme == Uri.UriSchemeHttp || result.Scheme == Uri.UriSchemeHttps);
    }

    public bool Equals(NotificationAddress? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return Channel == other.Channel && Value == other.Value;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as NotificationAddress);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Channel, Value);
    }

    public override string ToString()
    {
        return $"{Channel}: {Value}";
    }

    public static bool operator ==(NotificationAddress? left, NotificationAddress? right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(NotificationAddress? left, NotificationAddress? right)
    {
        return !Equals(left, right);
    }
}