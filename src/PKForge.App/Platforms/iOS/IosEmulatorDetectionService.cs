using PKForge.Domain;
using System.Runtime.CompilerServices;

namespace PKForge.App;

/// <summary>
/// Finds saves in emulator folders. Reports nothing yet, with a diagnostic that says why,
/// so the scan report tells the player instead of looking like a failed search.
/// </summary>
/// <remarks>
/// Stub. Phase 3 of the iOS port implements this over <c>NSFileManager</c>: it walks the
/// LiveContainer guest containers (<c>Data/Application/&lt;UUID&gt;/Documents</c>) and
/// reuses <see cref="EmulatorSaveHeuristics"/>, <see cref="ThreeDsSaveLayout"/> and
/// <see cref="SaveNoise"/> unchanged.
/// </remarks>
public sealed class IosEmulatorDetectionService : IIncrementalEmulatorDetectionService
{
    internal const string NotImplementedYet =
        "Finding saves is not implemented on iOS yet (Phase 3 of the iOS port).";

    public ValueTask<EmulatorScanResult> ScanAsync(string treeId, EmulatorKind kind, CancellationToken cancellationToken = default) =>
        new(new EmulatorScanResult([], 0, [], [NotImplementedYet]));

    public async IAsyncEnumerable<EmulatorScanUpdate> ScanIncrementalAsync(
        string treeId, EmulatorKind kind,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // An async iterator must yield: publish the completion event the caller waits for.
        await Task.CompletedTask;
        yield return new EmulatorScanUpdate(null, true, Diagnostics: [NotImplementedYet]);
    }
}
