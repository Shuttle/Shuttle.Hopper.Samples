using OpenTelemetry.Trace;
using Shuttle.Contract;

namespace Orders.Hosting;

/// <summary>
///     Drops root spans whose name is in the given set and records everything else; used as the root sampler of a
///     `ParentBasedSampler` so that child spans simply follow their parent's decision.
/// </summary>
public class IgnoreRootSpanSampler(IEnumerable<string> ignoredRootSpanNames) : Sampler
{
    private readonly HashSet<string> _ignoredRootSpanNames = new(Guard.AgainstNull(ignoredRootSpanNames), StringComparer.Ordinal);

    public override SamplingResult ShouldSample(in SamplingParameters samplingParameters)
    {
        return _ignoredRootSpanNames.Contains(samplingParameters.Name)
            ? new(SamplingDecision.Drop)
            : new(SamplingDecision.RecordAndSample);
    }
}
