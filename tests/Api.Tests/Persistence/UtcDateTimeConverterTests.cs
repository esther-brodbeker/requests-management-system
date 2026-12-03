using Infrastructure.Persistence.Converters;

namespace Api.Tests.Persistence;

public class UtcDateTimeConverterTests
{
    [Fact]
    public void ValueReadFromDatabase_IsMarkedAsUtc_WithoutChangingTheTime()
    {
        var converter = new UtcDateTimeConverter();
        var stored = new DateTime(2026, 7, 22, 4, 9, 3, DateTimeKind.Unspecified);

        var read = (DateTime)converter.ConvertFromProvider(stored)!;

        Assert.Equal(DateTimeKind.Utc, read.Kind);
        Assert.Equal(stored.Ticks, read.Ticks);
    }
}
