using PKForge.Domain;

namespace PKForge.App;

/// <summary>
/// iOS save bytes: plain files under a path, with no document-provider indirection.
/// </summary>
/// <remarks>
/// Stub. Phase 2 of the iOS port implements this over <c>NSFileManager</c>; a
/// <c>documentId</c> is an absolute path, and inside LiveContainer every guest app's
/// files are reachable because they share one sandbox.
/// </remarks>
public sealed class IosSaveFileAccess : ISaveFileAccess
{
    internal const string NotImplementedYet =
        "Reading and writing saves is not implemented on iOS yet (Phase 2 of the iOS port).";

    public ValueTask<ReadOnlyMemory<byte>> ReadAsync(string documentId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);

    public ValueTask WriteAtomicallyAsync(string documentId, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);
}
