using UIKit;

namespace PKForge.App;

/// <summary>
/// The process entry point. UIKit owns the run loop from here; every frame after
/// startup is drawn by MAUI and PKForge.Chrome, exactly as on Android.
/// </summary>
public class Program
{
    public static void Main(string[] args) => UIApplication.Main(args, null, typeof(AppDelegate));
}
