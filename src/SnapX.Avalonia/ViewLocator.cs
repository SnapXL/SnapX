// SPDX-License-Identifier: GPL-3.0-or-later

namespace SnapX.Avalonia;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using SnapX.Avalonia.Views;
using SnapX.UI.Abstractions.ViewModels;

/// <summary>
/// Given a view model, returns the corresponding view if possible.
/// </summary>
internal class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        return param switch
        {
            MainViewModel => new MainWindow(),
            null => null,

            _ => new TextBlock
            {
                Text = $"Not Found: {param.GetType().Name}",
            },
        };
    }

    public bool Match(object? data)
    {
        return data is ViewModelBase;
    }
}
