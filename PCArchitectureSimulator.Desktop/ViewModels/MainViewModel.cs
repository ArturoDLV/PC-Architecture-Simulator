using CommunityToolkit.Mvvm.ComponentModel;

using System.Collections.ObjectModel;

using PublicAPI;

namespace PC_Architecture_Simulator.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Greeting { get; set; } = "Welcome to Avalonia!";

    [ObservableProperty]
    public ObservableCollection<CircuitExpression> circuitAdditions = new ObservableCollection<CircuitExpression>();
}