using PKForge.Domain;

namespace PKForge.App;

/// <summary>Picks a save file through the system document picker.</summary>
/// <remarks>
/// Stub. Phase 2 of the iOS port implements this with
/// <c>UIDocumentPickerViewController</c>; a picked file comes back as a security-scoped
/// URL, and only saves coming from Files or iCloud need that — emulator saves that live
/// beside PKForge in LiveContainer are reachable by path instead.
/// </remarks>
public sealed class IosDocumentPicker : IDocumentPicker
{
    internal const string NotImplementedYet =
        "Picking a save file is not implemented on iOS yet (Phase 2 of the iOS port).";

    public ValueTask<PickedDocument?> PickSaveAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);

    public ValueTask<IReadOnlyList<PickedDocument>> PickManyAsync(CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(NotImplementedYet);
}
