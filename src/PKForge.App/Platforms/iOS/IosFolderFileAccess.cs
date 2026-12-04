using PKForge.Domain;

namespace PKForge.App;

/// <summary>Reads and writes named files inside a folder the player granted.</summary>
/// <remarks>
/// Stub. Phase 3 of the iOS port implements this over <c>NSFileManager</c>: a
/// <c>treeId</c> is a folder path, and <see cref="IFolderTreeAccess"/> uses plain
/// relative paths. Android needs SAF document ids for the same operations; iOS does not.
/// </remarks>
public sealed class IosFolderFileAccess : IFolderFileAccess, IFolderTreeAccess
{
    internal const string NotImplementedYet =
        "Reading and writing a granted folder is not implemented on iOS yet (Phase 3 of the iOS port).";

    public ValueTask<IReadOnlyList<PickedDocument>> ListFilesAsync(string treeId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);

    public ValueTask<ReadOnlyMemory<byte>> ReadFileAsync(string documentId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);

    public ValueTask WriteFileAsync(string treeId, string fileName, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);

    public ValueTask<string> WriteBesideAsync(string documentId, string fileName, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);

    public ValueTask<IReadOnlyList<FolderEntry>> ListTreeAsync(string treeId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);

    public ValueTask<byte[]> ReadAsync(string treeId, string path, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);

    public ValueTask WriteAsync(string treeId, string path, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);

    public ValueTask<bool> DeleteAsync(string treeId, string path, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);
}
