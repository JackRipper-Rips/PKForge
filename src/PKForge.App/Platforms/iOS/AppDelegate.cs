using Foundation;
using UIKit;

namespace PKForge.App;

/// <summary>
/// The iOS application delegate. UIKit hands control here from <see cref="Program"/>;
/// MAUI takes over from <see cref="MauiProgram.CreateMauiApp"/>.
/// </summary>
[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
