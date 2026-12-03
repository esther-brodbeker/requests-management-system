using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure.Persistence.Converters;

// SQL Server datetime2 does not store the DateTimeKind, so EF Core reads dates as Unspecified.
// All dates in this system are stored in UTC, so values read from the database are marked as UTC.
// Without this, JSON would serialize dates without the "Z" suffix and clients would read them as local time.
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
