using PKForge.Domain;

namespace PKForge.App;

/// <summary>Picks a folder the app may read and write, kept across launches.</summary>
/// <remarks>
/// Stub. Phase 3 of the iOS port implements this with
/// <c>UIDocumentPickerViewController(forOpeningContentTypes: [.folder])</c> plus a
/// persisted security-scoped bookmark, which is the iOS equivalent of an Android SAF
/// tree grant.
/// </remarks>
public sealed class IosFolderPicker : IFolderPicker
{
    internal const string NotImplementedYet =
        "Picking a folder is not implemented on iOS yet (Phase 3 of the iOS port).";

    public ValueTask<PickedFolder?> PickFolderAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);
}
