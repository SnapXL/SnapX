// SPDX-License-Identifier: GPL-3.0-or-later

namespace SnapX.Avalonia;

using global::Avalonia;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Markup.Xaml;
using SnapX.Avalonia.Views;
using SnapX.Infrastructure.Imaging;
using SnapX.UI.Abstractions.ViewModels;

internal sealed partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(),
            };
        }

        base.OnFrameworkInitializationCompleted();

        _ = RunSmokeTestsAsync();

#if DEBUG
        this.AttachDevTools();
#endif
    }

    private static async Task RunSmokeTestsAsync()
    {
        try
        {
            await Task.Factory.StartNew(
                async () =>
                {
                    await ImageDependencySmokeTest.RunAsync();
                    await ImageDependencySmokeTest.RunAsync();
                },
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default).Unwrap();
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync(ex.ToString());
        }
    }
}
