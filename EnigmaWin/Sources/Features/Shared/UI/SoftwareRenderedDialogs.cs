// SoftwareRenderedDialogs.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Windows;
using System.Windows.Interop;
using EnigmaWin.Views;

namespace EnigmaWin.Sources.Features.Shared.UI;

/// <summary>
/// Renders all windows except the main window in software. With hardware rendering a newly opened window sometimes
/// stays completely empty with some display adapters (seen with Parallels), although its content is present. Help and
/// other secondary windows show little, so software rendering is fast enough.
/// </summary>
public static class SoftwareRenderedDialogs
{
    /// <summary>Call once at startup, before windows are opened.</summary>
    public static void Register() =>
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnLoaded));

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is MainWindow || sender is not Window window) return;
        if (PresentationSource.FromVisual(window) is HwndSource { CompositionTarget: { } target })
            target.RenderMode = RenderMode.SoftwareOnly;
    }
}
