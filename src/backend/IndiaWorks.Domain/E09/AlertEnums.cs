namespace IndiaWorks.Domain.E09;

public static class AlertChannel
{
    public const string Sms = "SMS";
    public const string WhatsApp = "WHATSAPP";
    public const string Email = "EMAIL";
    public const string Push = "PUSH";

    public static readonly string[] All = { Sms, WhatsApp, Email, Push };

    public static bool IsValid(string channel) =>
        System.Array.Exists(All, c => string.Equals(c, channel, System.StringComparison.OrdinalIgnoreCase));
}

public static class AlertFrequency
{
    public const string Instant = "INSTANT";
    public const string Daily = "DAILY";
    public const string Weekly = "WEEKLY";
    public const string Custom = "CUSTOM";

    public static readonly string[] All = { Instant, Daily, Weekly, Custom };

    public static bool IsValid(string frequency) =>
        System.Array.Exists(All, f => string.Equals(f, frequency, System.StringComparison.OrdinalIgnoreCase));
}

public static class AlertRunStatus
{
    public const string Started = "STARTED";
    public const string Completed = "COMPLETED";
    public const string Failed = "FAILED";
}

public static class AlertDeliveryStatus
{
    public const string Queued = "QUEUED";
    public const string Sent = "SENT";
    public const string Delivered = "DELIVERED";
    public const string Failed = "FAILED";
    public const string Opened = "OPENED";
    public const string Clicked = "CLICKED";
}
