// SPDX-License-Identifier: GPL-3.0-or-later

namespace SnapX.UI.Abstractions.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;

public sealed partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Greeting { get; set; } = "Welcome to HELL!";
}
