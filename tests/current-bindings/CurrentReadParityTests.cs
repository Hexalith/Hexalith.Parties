using System.Diagnostics;

using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.ValueObjects;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

using Shouldly;

namespace Hexalith.Parties.IntegrationTests.Identity;

public sealed class CurrentReadParityTests
{
    [Fact]
    public async Task IsolatedSourceAndPackageClientsExerciseSameHttpBoundary()
    {
        using var host = new CurrentBindingHost(true);
        await CurrentReadTests.SeedAsync(host);
        await CurrentReadTests.SeedAsync(host, "tenant-b");
        await CurrentReadTests.SeedAsync(host, "tenant-c");
        await host.SeedAsync(new("tenant-a", "party", "org"), PartyType.Organization);
        host.Clock.UtcNow = host.Clock.UtcNow.AddTicks(1);
        (await host.HumanAsync(new("tenant-c", "party", "party-1"), new RevokeHumanActorBinding(
            "tenant-c", "party-1", SyntheticBindingAuthority.First, 7, 2, 1, host.Clock.UtcNow,
            "01HX0000000000000000000012", "party-actor-current-v1"))).ShouldNotBeNull();
        host.Restart();
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        await using var app = builder.Build();
        app.Urls.Add("http://127.0.0.1:0");
        app.MapPost("/api/v1/queries", async (HttpContext context) =>
        {
            var headers = context.Request.Headers;
            using var input = new MemoryStream();
            await context.Request.Body.CopyToAsync(input, context.RequestAborted).ConfigureAwait(false);
            byte[] result = await host.QueryAsync(headers["Synthetic-Subject"].Single()!, headers["Synthetic-Tenant"].Single()!,
                input.ToArray(), headers["X-Correlation-ID"].Single()!, context.RequestAborted).ConfigureAwait(false);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Bytes(result, "application/json");
        });
        var token = TestContext.Current.CancellationToken;
        await app.StartAsync(token);
        try
        {
            string? expected = null;
            foreach (string mode in new[] { "source", "candidate" })
            {
                var info = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, UseShellExecute = false };
                info.ArgumentList.Add(Path.Combine(Path.GetTempPath(), mode, "probe", "Consumer.dll"));
                info.ArgumentList.Add(app.Urls.Single());
                using var process = Process.Start(info).ShouldNotBeNull();
                string output;
                try
                {
                    output = await process.StandardOutput.ReadToEndAsync(token);
                    await process.WaitForExitAsync(token);
                }
                finally
                {
                    if (!process.HasExited) process.Kill();
                    await process.WaitForExitAsync(CancellationToken.None);
                }
                process.ExitCode.ShouldBe(0);
                output.ShouldContain("current identity vectors passed");
                expected ??= output;
                output.ShouldBe(expected);
                TestContext.Current.TestOutputHelper!.WriteLine(mode + " " + output);
            }
        }
        finally { await app.StopAsync(CancellationToken.None); }
    }
}
