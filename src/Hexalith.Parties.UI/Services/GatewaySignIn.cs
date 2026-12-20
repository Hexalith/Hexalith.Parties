namespace Hexalith.Parties.UI.Services;

/// <summary>Signals the current router before a page can turn an expired session into a generic failure.</summary>
internal sealed class GatewaySignIn
{
    internal event Func<Task>? Required;

    internal Task RequestAsync() => Required?.Invoke() ?? Task.CompletedTask;
}
