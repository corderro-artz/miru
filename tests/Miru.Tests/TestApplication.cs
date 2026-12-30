using Avalonia;
using Avalonia.Headless;
using Vaporsoft.Miru.Tests;

[assembly: AvaloniaTestApplication(typeof(TestApplication))]

namespace Vaporsoft.Miru.Tests;

/// <summary>Starts the real application without a screen, and draws with the real renderer.</summary>
public static class TestApplication
{
    /// <summary>Prepares Avalonia. The test framework calls it.</summary>
    /// <returns>The builder.</returns>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
