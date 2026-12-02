namespace CodeLens.Browser.Tests;

/// <summary>Publishes and serves the site once for all the browser tests.</summary>
[CollectionDefinition(Name)]
public sealed class SiteCollection : ICollectionFixture<PublishedSite>
{
    public const string Name = "published site";
}
