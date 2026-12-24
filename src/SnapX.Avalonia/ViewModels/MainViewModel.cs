namespace SnapX.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;

internal sealed partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Greeting { get; set; } = "Welcome to HELL!";
}
