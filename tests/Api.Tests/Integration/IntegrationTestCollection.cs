namespace Api.Tests.Integration;

// All integration tests share one ApiFactory and one database, so xUnit runs them one after another.
// Unit tests are in other collections and still run in parallel.
[CollectionDefinition(Name)]
public sealed class IntegrationTestCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Integration";
}
