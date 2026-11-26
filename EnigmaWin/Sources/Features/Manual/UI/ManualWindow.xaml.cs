// ManualWindow.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Diagnostics;
using System.Windows;
using EnigmaWin.Sources.Features.Shared;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Web.WebView2.Core;

namespace EnigmaWin.Sources.Features.Manual.UI;

/// <summary>Shows the user manual in WebView2. The window is not modal, so it can stay open while working.</summary>
public partial class ManualWindow : Window
{
    private readonly ManualViewModel _viewModel;
    private readonly IRosetta _rosetta;

    public ManualWindow(ManualViewModel viewModel, IRosetta rosetta)
    {
        _viewModel = viewModel;
        _rosetta   = rosetta;
        InitializeComponent();
        DataContext = viewModel;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_viewModel.StartPage is null)
        {
            MessageBox.Show(this, _viewModel.NotFound, _viewModel.Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            Close();
            return;
        }
        if (!await WebView2Setup.EnsureInitializedAsync(WebViewControl, _rosetta)) return;

        var core = WebViewControl.CoreWebView2;
        core.SetVirtualHostNameToFolderMapping(ManualViewModel.HostName, _viewModel.ManualFolder,
                                               CoreWebView2HostResourceAccessKind.DenyCors);
        core.NavigationStarting  += OnNavigationStarting;
        core.NewWindowRequested  += OnNewWindowRequested;
        WebViewControl.Source = _viewModel.StartPage;
    }

    // Links outside the manual open in the default browser.
    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) || ManualViewModel.IsManualPage(uri)) return;
        e.Cancel = true;
        OpenExternally(uri);
    }

    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri)) return;
        if (ManualViewModel.IsManualPage(uri)) WebViewControl.Source = uri;
        else OpenExternally(uri);
    }

    private static void OpenExternally(Uri uri)
    {
        if (uri.Scheme is not ("http" or "https" or "mailto")) return;
        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e) => Close();
}
