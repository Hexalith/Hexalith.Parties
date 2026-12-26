using System.Collections.Concurrent;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Hexalith.Parties.Contracts.Authorization;

namespace Hexalith.Parties.IntegrationTests.Gateway;

/// <summary>Transparent loopback reverse proxy recording real gateway traffic without altering credentials or payloads.</summary>
internal sealed class ObservingGatewayProxy : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly Uri _upstream;
    private readonly HttpClient _forwardClient;
    private readonly HttpListener _proxyListener;
    private readonly HttpListener _controlListener;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _proxyLoop;
    private readonly Task _controlLoop;
    private readonly ConcurrentQueue<GatewayTrafficRecord> _records = new();
    private readonly ConcurrentDictionary<string, byte> _observedBearerTokens = new(StringComparer.Ordinal);
    private string? _nextDegradedAge;
    private int _disposed;

    private ObservingGatewayProxy(Uri upstream, int proxyPort, int controlPort)
    {
        _upstream = upstream;
        ProxyBaseUri = new Uri($"http://127.0.0.1:{proxyPort}/");
        ControlBaseUri = new Uri($"http://127.0.0.1:{controlPort}/");
        _forwardClient = new HttpClient(new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.None,
            UseProxy = false,
        })
        {
            Timeout = TimeSpan.FromSeconds(60),
        };
        _proxyListener = new HttpListener();
        _proxyListener.Prefixes.Add(ProxyBaseUri.AbsoluteUri);
        _proxyListener.Start();

        _controlListener = new HttpListener();
        _controlListener.Prefixes.Add(ControlBaseUri.AbsoluteUri);
        _controlListener.Start();

        _proxyLoop = RunLoopAsync(_proxyListener, HandleProxyRequestAsync, _cts.Token);
        _controlLoop = RunLoopAsync(_controlListener, HandleControlRequestAsync, _cts.Token);
    }

    /// <summary>Gets the loopback proxy URI passed to standalone Parties UI as <c>Parties:BaseUrl</c>.</summary>
    internal Uri ProxyBaseUri { get; }

    /// <summary>Gets the separate loopback control URI used by the qualification driver.</summary>
    internal Uri ControlBaseUri { get; }

    /// <summary>Starts the transparent proxy forwarding to <paramref name="upstream"/>.</summary>
    internal static ObservingGatewayProxy Start(Uri upstream)
    {
        int proxyPort = ReserveLoopbackPort();
        int controlPort = ReserveLoopbackPort();
        return new ObservingGatewayProxy(upstream, proxyPort, controlPort);
    }

    /// <summary>Returns a snapshot of all recorded gateway requests in arrival order.</summary>
    internal GatewayTrafficRecord[] SnapshotTraffic() => _records.ToArray();

    /// <summary>Returns unique raw bearer tokens observed on outbound UI-to-gateway requests for no-leak auditing.</summary>
    internal string[] SnapshotObservedBearerTokens() => _observedBearerTokens.Keys.ToArray();

    /// <summary>Arms a degraded-header overlay for subsequent query responses, or clears it when <paramref name="staleAgeSeconds"/> is null.</summary>
    internal void SetDegradedHeaders(string? staleAgeSeconds)
        => Volatile.Write(ref _nextDegradedAge, staleAgeSeconds);

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        await _cts.CancelAsync().ConfigureAwait(false);
        try { _proxyListener.Stop(); } catch { }
        try { _controlListener.Stop(); } catch { }
        try { _proxyListener.Close(); } catch { }
        try { _controlListener.Close(); } catch { }
        try { await Task.WhenAll(_proxyLoop, _controlLoop).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false); } catch { }
        _forwardClient.Dispose();
        _cts.Dispose();
    }

    private static async Task RunLoopAsync(HttpListener listener, Func<HttpListenerContext, CancellationToken, Task> handler, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync().WaitAsync(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (HttpListenerException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }

            _ = Task.Run(() => handler(context, token), token);
        }
    }

    private async Task HandleProxyRequestAsync(HttpListenerContext context, CancellationToken token)
    {
        try
        {
            HttpListenerRequest incoming = context.Request;
            string rawUrl = incoming.RawUrl ?? "/";
            Uri targetUri = new(_upstream, rawUrl.TrimStart('/'));

            byte[] bodyBytes = Array.Empty<byte>();
            if (incoming.HasEntityBody)
            {
                using MemoryStream buffer = new();
                await incoming.InputStream.CopyToAsync(buffer, token).ConfigureAwait(false);
                bodyBytes = buffer.ToArray();
            }

            using HttpRequestMessage outbound = new(new HttpMethod(incoming.HttpMethod), targetUri);
            if (bodyBytes.Length > 0)
            {
                outbound.Content = new ByteArrayContent(bodyBytes);
            }

            string? rawBearer = null;
            foreach (string? headerName in incoming.Headers.AllKeys)
            {
                if (string.IsNullOrWhiteSpace(headerName)
                    || headerName.Equals("Host", StringComparison.OrdinalIgnoreCase)
                    || headerName.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)
                    || headerName.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase)
                    || headerName.Equals("Connection", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string[] values = incoming.Headers.GetValues(headerName) ?? [];
                if (headerName.Equals("Authorization", StringComparison.OrdinalIgnoreCase) && values.Length > 0)
                {
                    string auth = values[0];
                    if (auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    {
                        rawBearer = auth["Bearer ".Length..].Trim();
                        if (rawBearer.Length > 0)
                        {
                            _observedBearerTokens.TryAdd(rawBearer, 0);
                        }
                    }
                }

                if (!outbound.Headers.TryAddWithoutValidation(headerName, values))
                {
                    outbound.Content?.Headers.TryAddWithoutValidation(headerName, values);
                }
            }

            using HttpResponseMessage upstreamResponse = await _forwardClient
                .SendAsync(outbound, HttpCompletionOption.ResponseContentRead, token)
                .ConfigureAwait(false);
            byte[] responseBytes = await upstreamResponse.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);

            HttpListenerResponse outgoing = context.Response;
            outgoing.StatusCode = (int)upstreamResponse.StatusCode;
            foreach (KeyValuePair<string, IEnumerable<string>> header in upstreamResponse.Headers)
            {
                if (header.Key.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase)
                    || header.Key.Equals("Connection", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foreach (string value in header.Value)
                {
                    outgoing.Headers.Add(header.Key, value);
                }
            }

            foreach (KeyValuePair<string, IEnumerable<string>> header in upstreamResponse.Content.Headers)
            {
                if (header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)
                    || header.Key.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (header.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
                {
                    outgoing.ContentType = string.Join(", ", header.Value);
                    continue;
                }

                foreach (string value in header.Value)
                {
                    outgoing.Headers.Add(header.Key, value);
                }
            }

            string? degradedOverlay = Volatile.Read(ref _nextDegradedAge);
            if (!string.IsNullOrEmpty(degradedOverlay)
                && upstreamResponse.IsSuccessStatusCode
                && rawUrl.Contains("/api/v1/queries", StringComparison.OrdinalIgnoreCase))
            {
                outgoing.Headers["X-Service-Degraded"] = "true";
                outgoing.Headers["X-Stale-Data-Age"] = degradedOverlay;
            }

            string? responseDegraded = outgoing.Headers["X-Service-Degraded"];
            string? responseStaleAge = outgoing.Headers["X-Stale-Data-Age"];

            RecordTraffic(incoming.HttpMethod, rawUrl, rawBearer, bodyBytes, (int)upstreamResponse.StatusCode, responseDegraded, responseStaleAge);

            outgoing.ContentLength64 = responseBytes.Length;
            if (responseBytes.Length > 0)
            {
                await outgoing.OutputStream.WriteAsync(responseBytes, token).ConfigureAwait(false);
            }

            outgoing.OutputStream.Close();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            try
            {
                context.Response.StatusCode = (int)HttpStatusCode.BadGateway;
                context.Response.OutputStream.Close();
            }
            catch
            {
            }
        }
    }

    private async Task HandleControlRequestAsync(HttpListenerContext context, CancellationToken token)
    {
        try
        {
            string path = context.Request.Url?.AbsolutePath ?? "/";
            byte[] payload;
            if (path.Equals("/__qual/traffic", StringComparison.OrdinalIgnoreCase))
            {
                payload = JsonSerializer.SerializeToUtf8Bytes(SnapshotTraffic(), JsonOptions);
            }
            else if (path.Equals("/__qual/degraded", StringComparison.OrdinalIgnoreCase))
            {
                string? age = context.Request.QueryString["age"];
                SetDegradedHeaders(string.IsNullOrWhiteSpace(age) ? null : age);
                payload = JsonSerializer.SerializeToUtf8Bytes(new { degradedAge = Volatile.Read(ref _nextDegradedAge) }, JsonOptions);
            }
            else
            {
                context.Response.StatusCode = (int)HttpStatusCode.NotFound;
                context.Response.OutputStream.Close();
                return;
            }

            context.Response.StatusCode = (int)HttpStatusCode.OK;
            context.Response.ContentType = "application/json";
            context.Response.ContentLength64 = payload.Length;
            await context.Response.OutputStream.WriteAsync(payload, token).ConfigureAwait(false);
            context.Response.OutputStream.Close();
        }
        catch
        {
        }
    }

    private void RecordTraffic(
        string method,
        string path,
        string? rawBearer,
        byte[] bodyBytes,
        int statusCode,
        string? responseDegraded,
        string? responseStaleAge)
    {
        string? tokenSha = null;
        string? alg = null;
        string? iss = null;
        string? sub = null;
        string? partyIdClaim = null;
        string? tenantClaim = null;
        long? exp = null;

        if (!string.IsNullOrEmpty(rawBearer))
        {
            tokenSha = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawBearer)));
            try
            {
                JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(rawBearer);
                alg = jwt.Header.Alg;
                iss = jwt.Issuer;
                sub = jwt.Subject;
                partyIdClaim = jwt.Claims.FirstOrDefault(claim => claim.Type == PartiesClaimTypes.PartyId)?.Value;
                tenantClaim = jwt.Claims.FirstOrDefault(claim => claim.Type == PartiesClaimTypes.EventStoreTenant)?.Value;
                if (jwt.Payload.Expiration is long expSeconds)
                {
                    exp = expSeconds;
                }
            }
            catch
            {
            }
        }

        string? requestTenant = null;
        string? requestDomain = null;
        string? requestAggregateId = null;
        string? requestOperation = null;
        if (bodyBytes.Length > 0)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(bodyBytes);
                JsonElement root = document.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    requestTenant = ReadStringProperty(root, "tenant");
                    requestDomain = ReadStringProperty(root, "domain");
                    requestAggregateId = ReadStringProperty(root, "aggregateId");
                    requestOperation = ReadStringProperty(root, "queryType") ?? ReadStringProperty(root, "commandType");
                }
            }
            catch
            {
            }
        }

        _records.Enqueue(new GatewayTrafficRecord(
            DateTimeOffset.UtcNow,
            method,
            path,
            !string.IsNullOrEmpty(rawBearer),
            tokenSha,
            alg,
            iss,
            sub,
            partyIdClaim,
            tenantClaim,
            exp,
            requestTenant,
            requestDomain,
            requestAggregateId,
            requestOperation,
            statusCode,
            responseDegraded,
            responseStaleAge));
    }

    private static string? ReadStringProperty(JsonElement root, string name)
        => root.TryGetProperty(name, out JsonElement property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    private static int ReserveLoopbackPort()
    {
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
