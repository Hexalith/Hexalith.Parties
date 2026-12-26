using System.Diagnostics;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using Hexalith.Parties.Contracts.Authorization;

namespace Hexalith.Parties.IntegrationTests.Gateway;

/// <summary>Manages an ephemeral real Keycloak 26.6.4 OIDC container for live Story #3 relay qualification.</summary>
internal sealed class KeycloakQualificationRealm : IAsyncDisposable
{
    private const string KeycloakImage = "quay.io/keycloak/keycloak:26.6.4";
    private const string AdminUsername = "admin";
    private const string AdminPassword = "admin";
    internal const string RealmName = "hexalith";
    internal const string UiClientId = "hexalith-parties-ui";
    internal const string UiClientSecret = "parties-ui-dev-secret";
    internal const string DirectGrantClientId = "hexalith-eventstore";

    internal const string AdminSeedSubject = "00000000-0000-4000-8000-000000000001";
    internal const string ConsumerASubject = "11111111-1111-4111-8111-111111111111";
    internal const string ConsumerBSubject = "22222222-2222-4222-8222-222222222222";

    private readonly string _containerName;
    private readonly string _importDirectory;
    private readonly HttpClient _http;
    private int _disposed;

    private KeycloakQualificationRealm(string containerName, string importDirectory, int hostPort)
    {
        _containerName = containerName;
        _importDirectory = importDirectory;
        BaseUri = new Uri($"http://127.0.0.1:{hostPort}");
        Authority = $"http://127.0.0.1:{hostPort}/realms/{RealmName}";
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    }

    /// <summary>Gets the Keycloak root HTTP endpoint.</summary>
    internal Uri BaseUri { get; }

    /// <summary>Gets the OIDC realm authority URL (<c>http://127.0.0.1:&lt;port&gt;/realms/hexalith</c>).</summary>
    internal string Authority { get; }

    /// <summary>Starts a disposable Keycloak 26.6.4 container with the prepared realm import.</summary>
    internal static async Task<KeycloakQualificationRealm> StartAsync(
        string repositoryRoot,
        string tenantId,
        Uri uiOrigin,
        string partyIdA,
        string partyIdB,
        CancellationToken cancellationToken)
    {
        int port = ReserveLoopbackPort();
        string runId = Guid.NewGuid().ToString("N")[..10];
        string containerName = $"parties-story3-kc-{runId}";
        string importDir = Path.Combine(Path.GetTempPath(), $"parties-story3-kc-import-{runId}");
        Directory.CreateDirectory(importDir);

        string templatePath = Path.Combine(repositoryRoot, "src", "Hexalith.Parties.AppHost", "KeycloakRealms", "hexalith-realm.json");
        JsonObject realm = JsonNode.Parse(await File.ReadAllTextAsync(templatePath, cancellationToken).ConfigureAwait(false))!.AsObject();
        ConfigureRealm(realm, tenantId, uiOrigin, partyIdA, partyIdB);
        string importPath = Path.Combine(importDir, "hexalith-realm.json");
        await File.WriteAllTextAsync(importPath, realm.ToJsonString(new JsonSerializerOptions { WriteIndented = true }), cancellationToken).ConfigureAwait(false);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(importDir, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            File.SetUnixFileMode(importPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        }

        KeycloakQualificationRealm instance = new(containerName, importDir, port);
        try
        {
            await RunDockerAsync(
                [
                    "run", "-d", "--rm",
                    "--name", containerName,
                    "--label", "hexalith.parties.story3.qual=" + runId,
                    "-p", $"127.0.0.1:{port}:8080",
                    "-e", "KC_BOOTSTRAP_ADMIN_USERNAME=" + AdminUsername,
                    "-e", "KC_BOOTSTRAP_ADMIN_PASSWORD=" + AdminPassword,
                    "-v", $"{importDir}:/opt/keycloak/data/import:ro",
                    KeycloakImage,
                    "start-dev", "--import-realm",
                ],
                cancellationToken).ConfigureAwait(false);

            await instance.WaitUntilReadyAsync(cancellationToken).ConfigureAwait(false);
            return instance;
        }
        catch
        {
            await instance.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Requests a live RS256 access token from Keycloak using the direct-grant client.</summary>
    internal async Task<string> RequestDirectGrantAccessTokenAsync(string username, string password, CancellationToken cancellationToken)
    {
        using FormUrlEncodedContent form = new(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = DirectGrantClientId,
            ["username"] = username,
            ["password"] = password,
        });
        using HttpResponseMessage response = await _http
            .PostAsync($"{Authority}/protocol/openid-connect/token", form, cancellationToken)
            .ConfigureAwait(false);
        string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Keycloak direct-grant token request for '{username}' failed with HTTP {(int)response.StatusCode}: {body}");
        }

        using JsonDocument doc = JsonDocument.Parse(body);
        string token = doc.RootElement.GetProperty("access_token").GetString()!;
        JwtSecurityToken parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        if (!string.Equals(parsed.Header.Alg, "RS256", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Expected RS256 token from Keycloak, received '{parsed.Header.Alg}'.");
        }

        return token;
    }

    /// <summary>Updates the realm and <c>hexalith-parties-ui</c> access-token lifespan via Keycloak Admin REST API.</summary>
    internal async Task UpdateUiAccessTokenLifespanAsync(int seconds, CancellationToken cancellationToken)
    {
        string adminToken = await RequestMasterAdminTokenAsync(cancellationToken).ConfigureAwait(false);
        using HttpRequestMessage getRealm = new(HttpMethod.Get, $"{BaseUri}admin/realms/{RealmName}");
        getRealm.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        using HttpResponseMessage realmResponse = await _http.SendAsync(getRealm, cancellationToken).ConfigureAwait(false);
        realmResponse.EnsureSuccessStatusCode();
        JsonObject realmDoc = JsonNode.Parse(await realmResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false))!.AsObject();
        realmDoc["accessTokenLifespan"] = seconds;
        using HttpRequestMessage putRealm = new(HttpMethod.Put, $"{BaseUri}admin/realms/{RealmName}")
        {
            Content = new StringContent(realmDoc.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        putRealm.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        using HttpResponseMessage putRealmResponse = await _http.SendAsync(putRealm, cancellationToken).ConfigureAwait(false);
        putRealmResponse.EnsureSuccessStatusCode();

        using HttpRequestMessage getClients = new(HttpMethod.Get, $"{BaseUri}admin/realms/{RealmName}/clients?clientId={UiClientId}");
        getClients.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        using HttpResponseMessage clientsResponse = await _http.SendAsync(getClients, cancellationToken).ConfigureAwait(false);
        clientsResponse.EnsureSuccessStatusCode();
        JsonArray clients = JsonNode.Parse(await clientsResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false))!.AsArray();
        JsonObject client = clients[0]!.AsObject();
        string clientUuid = client["id"]!.GetValue<string>();
        JsonObject attributes = client["attributes"]?.AsObject() ?? new JsonObject();
        attributes["access.token.lifespan"] = seconds.ToString(CultureInfo.InvariantCulture);
        client["attributes"] = attributes;

        using HttpRequestMessage putClient = new(HttpMethod.Put, $"{BaseUri}admin/realms/{RealmName}/clients/{clientUuid}")
        {
            Content = new StringContent(client.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        putClient.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        using HttpResponseMessage putClientResponse = await _http.SendAsync(putClient, cancellationToken).ConfigureAwait(false);
        putClientResponse.EnsureSuccessStatusCode();
    }

    /// <summary>Ends active Keycloak SSO sessions for a user via Keycloak Admin REST API.</summary>
    internal async Task LogoutUserSessionsAsync(string userId, CancellationToken cancellationToken)
    {
        string adminToken = await RequestMasterAdminTokenAsync(cancellationToken).ConfigureAwait(false);
        using HttpRequestMessage request = new(HttpMethod.Post, $"{BaseUri}admin/realms/{RealmName}/users/{userId}/logout");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        using HttpResponseMessage response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _http.Dispose();
        try
        {
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(20));
            await RunDockerAsync(["rm", "-f", _containerName], timeout.Token, ignoreFailure: true).ConfigureAwait(false);
        }
        catch
        {
        }

        try
        {
            if (Directory.Exists(_importDirectory))
            {
                Directory.Delete(_importDirectory, recursive: true);
            }
        }
        catch
        {
        }
    }

    private async Task WaitUntilReadyAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        string discoveryUrl = $"{Authority}/.well-known/openid-configuration";
        while (true)
        {
            timeout.Token.ThrowIfCancellationRequested();
            try
            {
                using HttpResponseMessage response = await _http.GetAsync(discoveryUrl, timeout.Token).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    string body = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
                    if (body.Contains("\"jwks_uri\"", StringComparison.Ordinal))
                    {
                        return;
                    }
                }
            }
            catch (HttpRequestException)
            {
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested && !timeout.IsCancellationRequested)
            {
            }

            await Task.Delay(TimeSpan.FromSeconds(1), timeout.Token).ConfigureAwait(false);
        }
    }

    private async Task<string> RequestMasterAdminTokenAsync(CancellationToken cancellationToken)
    {
        using FormUrlEncodedContent form = new(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "admin-cli",
            ["username"] = AdminUsername,
            ["password"] = AdminPassword,
        });
        using HttpResponseMessage response = await _http
            .PostAsync($"{BaseUri}realms/master/protocol/openid-connect/token", form, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
        return doc.RootElement.GetProperty("access_token").GetString()!;
    }

    private static void ConfigureRealm(JsonObject realm, string tenantId, Uri uiOrigin, string partyIdA, string partyIdB)
    {
        realm["accessTokenLifespan"] = 300;
        realm["ssoSessionIdleTimeout"] = 600;
        realm["ssoSessionMaxLifespan"] = 600;

        // Enable unmanaged attributes on Keycloak 26 declarative user profile so custom
        // tenants/domains/permissions/party_id/global_admin attributes import and emit cleanly.
        string userProfileConfig = JsonSerializer.Serialize(new
        {
            attributes = new object[]
            {
                new { name = "username", displayName = "${username}", permissions = new { view = new[] { "admin", "user" }, edit = new[] { "admin", "user" } }, multivalued = false },
                new { name = "email", displayName = "${email}", permissions = new { view = new[] { "admin", "user" }, edit = new[] { "admin", "user" } }, multivalued = false },
                new { name = "firstName", displayName = "${firstName}", permissions = new { view = new[] { "admin", "user" }, edit = new[] { "admin", "user" } }, multivalued = false },
                new { name = "lastName", displayName = "${lastName}", permissions = new { view = new[] { "admin", "user" }, edit = new[] { "admin", "user" } }, multivalued = false },
            },
            groups = new object[]
            {
                new { name = "user-metadata", displayHeader = "User metadata", displayDescription = "Attributes, which refer to user metadata" },
            },
            unmanagedAttributePolicy = "ENABLED",
        });
        realm["components"] = new JsonObject
        {
            ["org.keycloak.userprofile.UserProfileProvider"] = new JsonArray
            {
                new JsonObject
                {
                    ["providerId"] = "declarative-user-profile",
                    ["subComponents"] = new JsonObject(),
                    ["config"] = new JsonObject
                    {
                        ["kc.user.profile.config"] = new JsonArray { userProfileConfig },
                    },
                },
            },
        };

        JsonArray realmRoles = realm["roles"]!["realm"]!.AsArray();
        if (!realmRoles.Any(role => role?["name"]?.GetValue<string>() == "GlobalAdministrator"))
        {
            realmRoles.Add(new JsonObject
            {
                ["name"] = "GlobalAdministrator",
                ["description"] = "Synthetic qualification operator role.",
            });
        }

        string origin = uiOrigin.GetLeftPart(UriPartial.Authority);
        JsonArray clients = realm["clients"]!.AsArray();
        foreach (JsonNode? node in clients)
        {
            JsonObject client = node!.AsObject();
            string? clientId = client["clientId"]?.GetValue<string>();
            if (clientId == UiClientId)
            {
                client["redirectUris"] = new JsonArray { $"{origin}/signin-oidc" };
                client["webOrigins"] = new JsonArray { origin };
                JsonObject attributes = client["attributes"]?.AsObject() ?? new JsonObject();
                attributes["post.logout.redirect.uris"] = "+";
                attributes["access.token.lifespan"] = "300";
                client["attributes"] = attributes;
            }
            else if (clientId == DirectGrantClientId)
            {
                JsonArray mappers = client["protocolMappers"]!.AsArray();
                mappers.Add(new JsonObject
                {
                    ["name"] = "eventstore-ui-surface",
                    ["protocol"] = "openid-connect",
                    ["protocolMapper"] = "oidc-hardcoded-claim-mapper",
                    ["consentRequired"] = false,
                    ["config"] = new JsonObject
                    {
                        ["claim.name"] = "eventstore:surface",
                        ["claim.value"] = "ui",
                        ["jsonType.label"] = "String",
                        ["id.token.claim"] = "true",
                        ["access.token.claim"] = "true",
                        ["userinfo.token.claim"] = "false",
                    },
                });
                mappers.Add(new JsonObject
                {
                    ["name"] = "global-admin-mapper",
                    ["protocol"] = "openid-connect",
                    ["protocolMapper"] = "oidc-usermodel-attribute-mapper",
                    ["consentRequired"] = false,
                    ["config"] = new JsonObject
                    {
                        ["user.attribute"] = "global_admin",
                        ["claim.name"] = "global_admin",
                        ["jsonType.label"] = "boolean",
                        ["multivalued"] = "false",
                        ["id.token.claim"] = "false",
                        ["access.token.claim"] = "true",
                        ["userinfo.token.claim"] = "false",
                    },
                });
                mappers.Add(new JsonObject
                {
                    ["name"] = "role-mapper",
                    ["protocol"] = "openid-connect",
                    ["protocolMapper"] = "oidc-usermodel-realm-role-mapper",
                    ["consentRequired"] = false,
                    ["config"] = new JsonObject
                    {
                        ["claim.name"] = "role",
                        ["jsonType.label"] = "String",
                        ["multivalued"] = "true",
                        ["id.token.claim"] = "false",
                        ["access.token.claim"] = "true",
                        ["userinfo.token.claim"] = "false",
                    },
                });
                mappers.Add(new JsonObject
                {
                    ["name"] = "party-id-mapper",
                    ["protocol"] = "openid-connect",
                    ["protocolMapper"] = "oidc-usermodel-attribute-mapper",
                    ["consentRequired"] = false,
                    ["config"] = new JsonObject
                    {
                        ["user.attribute"] = PartiesClaimTypes.PartyId,
                        ["claim.name"] = PartiesClaimTypes.PartyId,
                        ["jsonType.label"] = "String",
                        ["multivalued"] = "false",
                        ["id.token.claim"] = "false",
                        ["access.token.claim"] = "true",
                        ["userinfo.token.claim"] = "false",
                    },
                });
            }
        }

        JsonArray users = realm["users"]!.AsArray();
        users.Add(BuildUser(
            AdminSeedSubject,
            "admin-seed",
            "Admin",
            "Seed",
            "admin-seed@synthetic.example",
            "admin-seed-pass",
            ["Admin", "GlobalAdministrator"],
            tenantId,
            ["commands:*", "queries:*", "command:submit", "query:read", "admin:read", "admin:write"],
            partyId: null,
            globalAdmin: true));
        users.Add(BuildUser(
            ConsumerASubject,
            "consumer-a",
            "Alice",
            "Alpha",
            "alice.alpha@synthetic.example",
            "consumer-a-pass",
            ["Consumer"],
            tenantId,
            ["command:submit", "query:read", "command:query"],
            partyId: partyIdA,
            globalAdmin: false));
        users.Add(BuildUser(
            ConsumerBSubject,
            "consumer-b",
            "Bob",
            "Beta",
            "bob.beta@synthetic.example",
            "consumer-b-pass",
            ["Consumer"],
            tenantId,
            ["command:submit", "query:read", "command:query"],
            partyId: partyIdB,
            globalAdmin: false));
    }

    private static JsonObject BuildUser(
        string id,
        string username,
        string firstName,
        string lastName,
        string email,
        string password,
        string[] roles,
        string tenantId,
        string[] permissions,
        string? partyId,
        bool globalAdmin)
    {
        JsonObject attributes = new()
        {
            ["tenants"] = new JsonArray { tenantId },
            ["domains"] = new JsonArray { "party" },
            ["permissions"] = new JsonArray(permissions.Select(permission => (JsonNode)JsonValue.Create(permission)!).ToArray()),
        };
        if (partyId is not null)
        {
            attributes[PartiesClaimTypes.PartyId] = new JsonArray { partyId };
        }

        if (globalAdmin)
        {
            attributes["global_admin"] = new JsonArray { "true" };
        }

        return new JsonObject
        {
            ["id"] = id,
            ["username"] = username,
            ["firstName"] = firstName,
            ["lastName"] = lastName,
            ["enabled"] = true,
            ["email"] = email,
            ["emailVerified"] = true,
            ["requiredActions"] = new JsonArray(),
            ["realmRoles"] = new JsonArray(roles.Select(role => (JsonNode)JsonValue.Create(role)!).ToArray()),
            ["credentials"] = new JsonArray
            {
                new JsonObject
                {
                    ["type"] = "password",
                    ["value"] = password,
                    ["temporary"] = false,
                },
            },
            ["attributes"] = attributes,
        };
    }

    private static async Task RunDockerAsync(string[] arguments, CancellationToken cancellationToken, bool ignoreFailure = false)
    {
        ProcessStartInfo startInfo = new("docker")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (string arg in arguments)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start docker process.");
        Task<string> stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        string outText = await stdout.ConfigureAwait(false);
        string errText = await stderr.ConfigureAwait(false);
        if (!ignoreFailure && process.ExitCode != 0)
        {
            throw new InvalidOperationException($"docker {string.Join(' ', arguments)} failed (exit {process.ExitCode}): {outText}\n{errText}");
        }
    }

    private static int ReserveLoopbackPort()
    {
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
