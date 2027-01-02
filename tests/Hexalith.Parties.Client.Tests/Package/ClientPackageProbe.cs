namespace Hexalith.Parties.Client.Tests.Package;

internal sealed record ClientPackageProbe(
    string FeedDirectory,
    string ClientPackagePath,
    string ClientPackageVersion,
    string EventStoreVersion);
