using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;

using DigitalLogicConcepts;
using PublicAPI;

namespace PC_Architecture_Simulator.Views;

public sealed class SimulationStateOption
{
    public SimulationStateOption(LogicState state, string label, IBrush foreground)
    {
        State = state;
        Label = label;
        Foreground = foreground;
    }

    public LogicState State { get; }
    public string Label { get; }
    public IBrush Foreground { get; }
}

public sealed class SimulationNodeViewModel : ObservableObject
{
    private static readonly SimulationStateOption[] AvailableStates =
    {
        new(LogicState.Low, "Low (0)", Brushes.Red),
        new(LogicState.High, "High (1)", Brushes.Green),
        new(LogicState.HighImpedance, "High Impedance (Z)", Brushes.Gray),
        new(LogicState.Unknown, "Unknown (X)", Brushes.Yellow)
    };

    private LogicState _state;

    public SimulationNodeViewModel(string name)
    {
        Name = name;
    }

    public string Name { get; }
    public IReadOnlyList<SimulationStateOption> StateOptions => AvailableStates;

    public SimulationStateOption SelectedOption
    {
        get => AvailableStates.First(option => option.State == State);
        set => State = value.State;
    }

    public LogicState State
    {
        get => _state;
        set
        {
            if (SetProperty(ref _state, value))
            {
                OnPropertyChanged(nameof(StateLabel));
                OnPropertyChanged(nameof(StateBrush));
                OnPropertyChanged(nameof(SelectedOption));
            }
        }
    }

    public string StateLabel => SelectedOption.Label;
    public IBrush StateBrush => SelectedOption.Foreground;
}

public partial class SimulationWindow : Window
{
    private readonly CircuitInterface Simulation;
    private readonly ObservableCollection<SimulationNodeViewModel> InputNodes = new();
    private readonly ObservableCollection<SimulationNodeViewModel> OtherNodes = new();
    private readonly ObservableCollection<ulong> Savepoints = new();
    private bool IsRefreshing = true;

    public SimulationWindow()
        : this(CreateEmptySimulation(), Array.Empty<CircuitExpression>())
    {
    }

    public SimulationWindow(CircuitInterface simulation, IReadOnlyList<CircuitExpression> expressions)
    {
        InitializeComponent();
        Simulation = simulation;
        CircuitList.ItemsSource = expressions;
        InputNodeList.ItemsSource = InputNodes;
        OtherNodeList.ItemsSource = OtherNodes;
        SavepointList.ItemsSource = Savepoints;

        PopulateNodes(expressions);
        RefreshSimulationState();
        SetStatus("Circuit built. The simulation starts at 0 ps.", false);
    }

    private static CircuitInterface CreateEmptySimulation()
    {
        CircuitInterface simulation = new CircuitInterface();
        simulation.BuildCircuit();
        return simulation;
    }

    private void PopulateNodes(IReadOnlyList<CircuitExpression> expressions)
    {
        HashSet<string> inputNames = new(StringComparer.Ordinal);
        HashSet<string> outputNames = new(StringComparer.Ordinal);
        List<string> orderedInputNames = new();
        List<string> orderedOutputNames = new();

        foreach (CircuitExpression expression in expressions)
        {
            int assignmentIndex = expression.Expression.IndexOf('=');
            if (assignmentIndex < 0)
            {
                continue;
            }

            string leftExpression = expression.Expression.Substring(0, assignmentIndex);
            for (int i = 0; i < leftExpression.Length;)
            {
                if (!Char.IsLetter(leftExpression[i]))
                {
                    i++;
                    continue;
                }

                int start = i;
                while (i < leftExpression.Length && Char.IsLetter(leftExpression[i]))
                {
                    i++;
                }

                string name = leftExpression.Substring(start, i - start);
                if (inputNames.Add(name))
                {
                    orderedInputNames.Add(name);
                }
            }

            string outputName = expression.Expression.Substring(assignmentIndex + 1);
            if (outputNames.Add(outputName))
            {
                orderedOutputNames.Add(outputName);
            }
        }

        foreach (string outputName in orderedOutputNames)
        {
            inputNames.Remove(outputName);
        }

        foreach (string inputName in orderedInputNames)
        {
            if (inputNames.Contains(inputName))
            {
                InputNodes.Add(new SimulationNodeViewModel(inputName));
            }
        }

        foreach (string outputName in orderedOutputNames)
        {
            OtherNodes.Add(new SimulationNodeViewModel(outputName));
        }
    }

    private void RefreshSimulationState()
    {
        IsRefreshing = true;
        try
        {
            foreach (SimulationNodeViewModel node in InputNodes)
            {
                node.State = Simulation.GetNodeState(node.Name);
            }

            foreach (SimulationNodeViewModel node in OtherNodes)
            {
                node.State = Simulation.GetNodeState(node.Name);
            }

            SimulationTimeText.Text = $"Current simulation time: {Simulation.GetCurrentSimulationTime().ToString(CultureInfo.InvariantCulture)} ps";
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private void InputState_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (IsRefreshing ||
            sender is not ComboBox { DataContext: SimulationNodeViewModel node, SelectedItem: SimulationStateOption option })
        {
            return;
        }

        try
        {
            Simulation.ChangeInput(node.Name, option.State);
            RefreshSimulationState();
            SetStatus($"Changed input '{node.Name}' to {option.Label}.", false);
        }
        catch (ArgumentException ex)
        {
            SetStatus($"Could not change input '{node.Name}': {ex.Message}");
            RefreshSimulationState();
        }
        catch (InvalidOperationException ex)
        {
            SetStatus($"Could not change input '{node.Name}': {ex.Message}");
            RefreshSimulationState();
        }
    }

    private void NextEvent_OnClick(object? sender, RoutedEventArgs e)
    {
        ulong previousTime = Simulation.GetCurrentSimulationTime();
        try
        {
            Simulation.AdvanceToNextEvent();
            RefreshSimulationState();
            ulong currentTime = Simulation.GetCurrentSimulationTime();
            SetStatus(currentTime == previousTime
                ? "There are no pending events."
                : $"Advanced to {currentTime.ToString(CultureInfo.InvariantCulture)} ps.", false);
        }
        catch (ArgumentException ex)
        {
            SetStatus($"Could not advance the simulation: {ex.Message}");
        }
        catch (InvalidOperationException ex)
        {
            SetStatus($"Could not advance the simulation: {ex.Message}");
        }
        catch (OverflowException ex)
        {
            SetStatus($"Could not advance the simulation: {ex.Message}");
        }
    }

    private void SaveSavepoint_OnClick(object? sender, RoutedEventArgs e)
    {
        ulong timestamp = Simulation.GetCurrentSimulationTime();
        if (Savepoints.Contains(timestamp))
        {
            SetStatus($"A savepoint already exists at {timestamp.ToString(CultureInfo.InvariantCulture)} ps.");
            return;
        }

        try
        {
            Simulation.SaveSimulationState();
            Savepoints.Add(timestamp);
            SavepointList.SelectedItem = timestamp;
            SetStatus($"Saved simulation state at {timestamp.ToString(CultureInfo.InvariantCulture)} ps.", false);
        }
        catch (InvalidOperationException ex)
        {
            SetStatus($"Could not save the simulation state: {ex.Message}");
        }
    }

    private void Savepoint_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        LoadSavepointButton.IsEnabled = SavepointList.SelectedItem is ulong;
    }

    private void LoadSavepoint_OnClick(object? sender, RoutedEventArgs e)
    {
        if (SavepointList.SelectedItem is not ulong timestamp)
        {
            return;
        }

        try
        {
            Simulation.RestoreSimulationState(timestamp);
            RefreshSimulationState();
            SetStatus($"Restored simulation state from {timestamp.ToString(CultureInfo.InvariantCulture)} ps.", false);
        }
        catch (ArgumentException ex)
        {
            SetStatus($"Could not restore the savepoint: {ex.Message}");
        }
        catch (InvalidOperationException ex)
        {
            SetStatus($"Could not restore the savepoint: {ex.Message}");
        }
    }

    private void Back_OnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private void SetStatus(string message, bool isError = true)
    {
        StatusText.Text = message;
        StatusText.Foreground = isError
            ? Avalonia.Media.Brushes.Tomato
            : Avalonia.Media.Brushes.LightGreen;
        StatusText.IsVisible = !String.IsNullOrWhiteSpace(message);
    }

}
