using PKForge.Domain;

namespace PKForge.App;

/// <summary>
/// There is no second screen on iOS, so this host always reports unavailable and the UI
/// keeps the box grid and inspector inside the one window.
/// </summary>
/// <remarks>
/// Not a stub: single-screen is the port's decision, not a gap to fill. The interface was
/// written for this case — <see cref="ISecondaryDisplayHost.IsAvailable"/> false means the
/// content stays in the main UI.
/// </remarks>
public sealed class IosSecondaryDisplayHost : ISecondaryDisplayHost
{
    public bool IsAvailable => false;

    public ValueTask ShowAsync(CancellationToken cancellationToken = default) => ValueTask.CompletedTask;

    public ValueTask DismissAsync(CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
}
