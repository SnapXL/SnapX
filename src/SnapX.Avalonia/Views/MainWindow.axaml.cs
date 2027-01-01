// SPDX-License-Identifier: GPL-3.0-or-later

using Avalonia.Controls;

namespace SnapX.Avalonia.Views;

internal sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        this.InitializeComponent();
        StartupMetrics.Log("MainWindow constructed");
        Opened += OnOpened;
    }
    private void OnOpened(object? sender, EventArgs e)
    {
        StartupMetrics.Log("MainWindow opened");
    }
}
