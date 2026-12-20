using System.Net;

using Hexalith.FrontComposer.Shell.Services.Auth;
using Hexalith.Parties.UI.Services;
using Hexalith.Parties.UI.Status;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.Parties.UI.Tests;

/// <summary>
/// Story 1.7 AC2/AC4 (NFR8) — the degraded-header reader: a GET response carrying
/// <c>X-Service-Degraded</c>/<c>X-Stale-Data-Age</c> is captured into the per-circuit
/// <see cref="IDegradedStateAccessor"/>; an absent header leaves it not-degraded.
/// </summary>
public sealed class DegradedResponseHeaderHandlerTests
{
    [Fact]
    public async Task GetWithDegradedHeaders_SetsAccessorDegradedWithStaleAge()
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.Headers.Add(DegradedResponseHeaderHandler.ServiceDegradedHeader, "true");
        response.Headers.Add(DegradedResponseHeaderHandler.StaleDataAgeHeader, "45");

        var accessor = new DegradedStateAccessor();
        await SendGetAsync(accessor, response);

        accessor.IsDegraded.ShouldBeTrue();
        accessor.StaleDataAgeSeconds.ShouldBe(45);
        accessor.StatusKind.ShouldBe(StatusKind.Degraded);
    }

    [Fact]
    public async Task GetWithoutDegradedHeaders_LeavesAccessorNotDegraded()
    {
        var accessor = new DegradedStateAccessor();
        await SendGetAsync(accessor, new HttpResponseMessage(HttpStatusCode.OK));

        accessor.IsDegraded.ShouldBeFalse();
        accessor.StaleDataAgeSeconds.ShouldBeNull();
        accessor.StatusKind.ShouldBeNull();
    }

    [Theory]
    [InlineData("api/v1/commands")]
    [InlineData("api/v1/unrelated")]
    public async Task UnrelatedPost_DoesNotChangePriorDegradedSnapshot(string path)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.Headers.Add(DegradedResponseHeaderHandler.ServiceDegradedHeader, "true");
        response.Headers.Add(DegradedResponseHeaderHandler.StaleDataAgeHeader, "45");

        var accessor = new DegradedStateAccessor();
        accessor.Set(true, 12);
        await SendAsync(accessor, response, HttpMethod.Post, path);

        accessor.IsDegraded.ShouldBeTrue();
        accessor.StaleDataAgeSeconds.ShouldBe(12);
    }

    [Fact]
    public async Task QueryPost_ResolvesCallerPerSendAndClearsOnlyThatCallersSnapshot()
    {
        using ServiceProvider provider = new ServiceCollection()
            .AddScoped<IDegradedStateAccessor, DegradedStateAccessor>()
            .BuildServiceProvider(validateScopes: true);
        using IServiceScope first = provider.CreateScope();
        using IServiceScope second = provider.CreateScope();
        IDegradedStateAccessor firstState = first.ServiceProvider.GetRequiredService<IDegradedStateAccessor>();
        IDegradedStateAccessor secondState = second.ServiceProvider.GetRequiredService<IDegradedStateAccessor>();
        secondState.Set(true, 99);

        var circuit = new CircuitServicesAccessor { Services = first.ServiceProvider };
        var http = new HttpContextAccessor { HttpContext = new DefaultHttpContext { RequestServices = second.ServiceProvider } };
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.Headers.Add(DegradedResponseHeaderHandler.ServiceDegradedHeader, "true");
        response.Headers.Add(DegradedResponseHeaderHandler.StaleDataAgeHeader, "45");
        using var invoker = new HttpMessageInvoker(new DegradedResponseHeaderHandler(new GatewayCaller(circuit, http))
        {
            InnerHandler = new StubHandler(response),
        });
        using var query = new HttpRequestMessage(HttpMethod.Post, "https://gateway/prefix/api/v1/queries?x=y");
        _ = await invoker.SendAsync(query, CancellationToken.None);
        firstState.StaleDataAgeSeconds.ShouldBe(45);
        secondState.StaleDataAgeSeconds.ShouldBe(99);

        circuit.Services = null;
        response.Headers.Clear();
        using var next = new HttpRequestMessage(HttpMethod.Post, "https://gateway/api/v1/queries");
        _ = await invoker.SendAsync(next, CancellationToken.None);
        secondState.IsDegraded.ShouldBeFalse();
        secondState.StaleDataAgeSeconds.ShouldBeNull();
        firstState.StaleDataAgeSeconds.ShouldBe(45);
    }

    [Fact]
    public async Task GetDegradedWithoutStaleAgeHeader_IsDegradedWithNullAge()
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.Headers.Add(DegradedResponseHeaderHandler.ServiceDegradedHeader, "true");

        var accessor = new DegradedStateAccessor();
        await SendGetAsync(accessor, response).ConfigureAwait(true);

        accessor.IsDegraded.ShouldBeTrue();
        accessor.StaleDataAgeSeconds.ShouldBeNull(); // degraded, but no age was reported
        accessor.StatusKind.ShouldBe(StatusKind.Degraded);
    }

    [Fact]
    public async Task GetDegradedWithMalformedStaleAgeHeader_IsDegradedWithNullAge()
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.Headers.Add(DegradedResponseHeaderHandler.ServiceDegradedHeader, "true");
        response.Headers.Add(DegradedResponseHeaderHandler.StaleDataAgeHeader, "not-a-number");

        var accessor = new DegradedStateAccessor();
        await SendGetAsync(accessor, response).ConfigureAwait(true);

        accessor.IsDegraded.ShouldBeTrue();
        accessor.StaleDataAgeSeconds.ShouldBeNull(); // un-parseable age is dropped, degraded still holds
    }

    [Fact]
    public async Task GetWithServiceDegradedFalse_LeavesAccessorNotDegraded()
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        response.Headers.Add(DegradedResponseHeaderHandler.ServiceDegradedHeader, "false");

        var accessor = new DegradedStateAccessor();
        await SendGetAsync(accessor, response).ConfigureAwait(true);

        accessor.IsDegraded.ShouldBeFalse();
        accessor.StatusKind.ShouldBeNull();
    }

    [Fact]
    public async Task FailedQuery_PreservesPreviousDegradedSnapshot()
    {
        var accessor = new DegradedStateAccessor();
        accessor.Set(true, 23);
        await SendAsync(accessor, new HttpResponseMessage(HttpStatusCode.ServiceUnavailable), HttpMethod.Post);

        accessor.IsDegraded.ShouldBeTrue();
        accessor.StaleDataAgeSeconds.ShouldBe(23);
    }

    [Fact]
    public async Task SecondHealthyGet_ClearsPriorDegradedState()
    {
        var accessor = new DegradedStateAccessor();

        var degraded = new HttpResponseMessage(HttpStatusCode.OK);
        degraded.Headers.Add(DegradedResponseHeaderHandler.ServiceDegradedHeader, "true");
        degraded.Headers.Add(DegradedResponseHeaderHandler.StaleDataAgeHeader, "12");
        await SendGetAsync(accessor, degraded).ConfigureAwait(true);
        accessor.IsDegraded.ShouldBeTrue();

        // A later healthy GET (no degraded header) clears the prior degraded snapshot, including the age.
        await SendGetAsync(accessor, new HttpResponseMessage(HttpStatusCode.OK)).ConfigureAwait(true);

        accessor.IsDegraded.ShouldBeFalse();
        accessor.StaleDataAgeSeconds.ShouldBeNull();
        accessor.StatusKind.ShouldBeNull();
    }

    private static Task SendGetAsync(IDegradedStateAccessor accessor, HttpResponseMessage response)
        => SendAsync(accessor, response, HttpMethod.Get);

    private static async Task SendAsync(IDegradedStateAccessor accessor, HttpResponseMessage response, HttpMethod method, string path = "api/v1/queries")
    {
        using ServiceProvider provider = new ServiceCollection().AddSingleton(accessor).BuildServiceProvider();
        var circuit = new CircuitServicesAccessor { Services = provider };
        var handler = new DegradedResponseHeaderHandler(new GatewayCaller(circuit, new HttpContextAccessor()))
        {
            InnerHandler = new StubHandler(response),
        };
        using var invoker = new HttpMessageInvoker(handler);
        using var request = new HttpRequestMessage(method, "http://localhost/" + path);
        _ = await invoker.SendAsync(request, CancellationToken.None).ConfigureAwait(false);
    }

    private sealed class StubHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(response);
    }
}
