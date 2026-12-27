using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Erasure;

/// <summary>
/// Validates <see cref="PartiesErasureWorkerOptions"/> at startup.
/// </summary>
public sealed class PartiesErasureWorkerOptionsValidator : IValidateOptions<PartiesErasureWorkerOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, PartiesErasureWorkerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> failures = [];

        if (options.GracePeriod < TimeSpan.Zero)
        {
            failures.Add($"{PartiesErasureWorkerOptions.SectionName}:GracePeriod must be greater than or equal to zero.");
        }

        if (options.OverduePendingThreshold <= TimeSpan.Zero)
        {
            failures.Add($"{PartiesErasureWorkerOptions.SectionName}:OverduePendingThreshold must be greater than zero.");
        }

        if (options.PollInterval <= TimeSpan.Zero)
        {
            failures.Add($"{PartiesErasureWorkerOptions.SectionName}:PollInterval must be greater than zero.");
        }

        if (options.LeaseDuration <= TimeSpan.Zero)
        {
            failures.Add($"{PartiesErasureWorkerOptions.SectionName}:LeaseDuration must be greater than zero.");
        }

        if (options.MaxBackoff < options.PollInterval)
        {
            failures.Add($"{PartiesErasureWorkerOptions.SectionName}:MaxBackoff must be greater than or equal to PollInterval.");
        }

        if (options.CommandStatusPollInterval <= TimeSpan.Zero)
        {
            failures.Add($"{PartiesErasureWorkerOptions.SectionName}:CommandStatusPollInterval must be greater than zero.");
        }

        if (options.CommandStatusTimeout <= TimeSpan.Zero)
        {
            failures.Add($"{PartiesErasureWorkerOptions.SectionName}:CommandStatusTimeout must be greater than zero.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}
