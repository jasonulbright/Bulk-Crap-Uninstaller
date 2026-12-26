// file: Themes/Fluent2/Fluent2Motion.cs
using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Markup.Xaml.Styling;

namespace Fluent2;

/// <summary>Adds the motion styles when Windows shows animations (Settings, Accessibility, Visual effects, Animation effects).</summary>
public static class Fluent2Motion
{
    /// <summary>True when Windows shows animations in windows. True on a system that is not Windows.</summary>
    public static bool IsEnabled()
    {
        if (!OperatingSystem.IsWindows()) return true;
        const uint SPI_GETCLIENTAREAANIMATION = 0x1042;
        return !SystemParametersInfo(SPI_GETCLIENTAREAANIMATION, 0, out var enabled, 0) || enabled;
    }

    /// <summary>Adds Motion.axaml to the styles of the application when animations are on.</summary>
    /// <param name="app">The application.</param>
    /// <param name="assemblyName">The name of the assembly that holds Themes/Fluent2/Motion.axaml.</param>
    public static void Apply(Application app, string assemblyName)
    {
        if (!IsEnabled()) return;
        var baseUri = new Uri($"avares://{assemblyName}/");
        app.Styles.Add(new StyleInclude(baseUri) { Source = new Uri($"avares://{assemblyName}/Themes/Fluent2/Motion.axaml") });
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint param, [MarshalAs(UnmanagedType.Bool)] out bool value, uint winIni);
}
