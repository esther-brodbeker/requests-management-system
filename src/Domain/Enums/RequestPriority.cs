namespace Domain.Enums;

// byte as the underlying type, so EF Core stores it as tinyint.
public enum RequestPriority : byte
{
    Low = 0,
    Medium = 1,
    High = 2
}
