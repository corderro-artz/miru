using Vaporsoft.Miru.ViewModels;

namespace Vaporsoft.Miru.Tests;

/// <summary>The application with the sample computer.</summary>
internal static class SampleApplication
{
    /// <summary>Creates the application as it is before its first reading.</summary>
    /// <returns>The application.</returns>
    public static MainViewModel Create() => new(options => new FakeCollector(options));

    /// <summary>Creates the application and shows a minute of readings.</summary>
    /// <returns>The application.</returns>
    public static MainViewModel Show()
    {
        var main = Create();
        for (var second = 60; second > 0; second--)
        {
            main.Show(SampleComputer.Load(-second, 34 + (10 * Math.Sin(second / 5.0)), 47 + (second / 12.0)));
        }

        main.Show(SampleComputer.Snapshot);
        main.Show(SampleComputer.Later);
        return main;
    }
}
