namespace Domain.Enums;

// byte as the underlying type, so EF Core stores it as tinyint.
public enum RequestStatus : byte
{
    New = 0,
    InProgress = 1,
    Waiting = 2,
    Completed = 3
}
