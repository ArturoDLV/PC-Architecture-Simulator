using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;

using Helpers;
using PublicAPI;

namespace PC_Architecture_Simulator.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        ConfigureNumericInput(InternalDelay, NumberStyles.Float);
        ConfigureNumericInput(InputCapacitance, NumberStyles.Float);
        ConfigureNumericInput(OutputResistance, NumberStyles.Float);
        ConfigureNumericInput(WireLength, NumberStyles.Float);
        ConfigureNumericInput(PropagationRate, NumberStyles.Float);
        InternalDelay.PropertyChanged += ParameterNumericInput_OnPropertyChanged;
        InputCapacitance.PropertyChanged += ParameterNumericInput_OnPropertyChanged;
        OutputResistance.PropertyChanged += ParameterNumericInput_OnPropertyChanged;
        WireLength.PropertyChanged += ParameterNumericInput_OnPropertyChanged;
        PropagationRate.PropertyChanged += ParameterNumericInput_OnPropertyChanged;
        Table.Columns[4].Binding = new Binding(nameof(CircuitExpression.WireLength))
        {
            StringFormat = "{0:F2} mm",
            ConverterCulture = CultureInfo.InvariantCulture
        };
        Table.Columns[5].Binding = new Binding(nameof(CircuitExpression.PropagationRate))
        {
            StringFormat = "{0:F2} ps/mm",
            ConverterCulture = CultureInfo.InvariantCulture
        };
        SizeChanged += Window_OnSizeChanged;
        UpdateResponsiveFontSize(Bounds.Width, Bounds.Height);
        UpdateParameterClearButton();
    }

    private static void ConfigureNumericInput(NumericUpDown input, NumberStyles parsingNumberStyle)
    {
        input.NumberFormat = CultureInfo.InvariantCulture.NumberFormat;
        input.ParsingNumberStyle = parsingNumberStyle;
    }

    private void ParameterNumericInput_OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        UpdateParameterClearButton();
    }

    private void ParameterInput_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        UpdateParameterClearButton();
    }

    private void UpdateParameterClearButton()
    {
        ClearParametersButton.IsEnabled =
            !String.IsNullOrEmpty(Expression.Text) ||
            !String.IsNullOrEmpty(InternalDelay.Text) ||
            !String.IsNullOrEmpty(InputCapacitance.Text) ||
            !String.IsNullOrEmpty(OutputResistance.Text) ||
            !String.IsNullOrEmpty(WireLength.Text) ||
            !String.IsNullOrEmpty(PropagationRate.Text);
    }

    private void UpdateCircuitActionButtons()
    {
        bool hasCircuitElements =
            Table.ItemsSource is ObservableCollection<CircuitExpression> additions &&
            additions.Count > 0;

        SimulateButton.IsEnabled = hasCircuitElements;
        ClearCircuitButton.IsEnabled = hasCircuitElements;
    }

    private void Window_OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateResponsiveFontSize(e.NewSize.Width, e.NewSize.Height);
    }

    private void UpdateResponsiveFontSize(double width, double height)
    {
        double scale = Math.Min(width / 1280, height / 720);
        scale = Math.Clamp(scale, 0.8, 1.5);
        TextElement.SetFontSize(ResponsiveRoot, 14 * scale);
    }

    private List<CircuitExpression> CircuitExpressions = new List<CircuitExpression>();

    private void Expression_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AddToCircuit_OnClick(sender!, e);
            e.Handled = true;
        }
    }

    private void AddToCircuit_OnClick(object sender, RoutedEventArgs e)
    {
        if (Expression.Text == null || Expression.Text.Length == 0)
        {
            Expression.Text = "EXPRESSION CANNOT BE EMPTY";
            Expression.Foreground = Avalonia.Media.Brushes.Red;
            return;
        }

        string expression = Expression.Text;
        expression = expression.Replace(" ", String.Empty);
        expression = expression.Replace("\t", String.Empty);
        expression = expression.Replace("\n", String.Empty);
        expression = expression.Replace("\0", String.Empty);

        if (BinaryParser.IsAlphabet(expression) == false)
        {
            Expression.Text = "INVALID CHARACTERS";
            Expression.Foreground = Avalonia.Media.Brushes.Red;
            return;
        }

        ImmutableArray<String>? error = BinaryParser.ValidateSyntax(expression);
        if (error != null)
        {
            Expression.Text = "INVALID SYNTAX: " + String.Join(" ", error);
            Expression.Foreground = Avalonia.Media.Brushes.Red;
            return;
        }

        if (InternalDelay.Text == null)
        {
            InternalDelay.Text = "2000";
        }
        if (!UInt32.TryParse(InternalDelay.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint internalDelay))
        {
            InternalDelay.Text = "INVALID VALUE";
            InternalDelay.Foreground = Avalonia.Media.Brushes.Red;
            return;
        }
        
        if (InputCapacitance.Text == null)
        {
            InputCapacitance.Text = "5";
        }
        if (!UInt32.TryParse(InputCapacitance.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint inputCapacitance))
        {
            InputCapacitance.Text = "INVALID VALUE";
            InputCapacitance.Foreground = Avalonia.Media.Brushes.Red;
            return;
        }

        if (OutputResistance.Text == null)
        {
            OutputResistance.Text = "30";
        }
        if (!UInt32.TryParse(OutputResistance.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint driverResistance))
        {
            OutputResistance.Text = "INVALID VALUE";
            OutputResistance.Foreground = Avalonia.Media.Brushes.Red;
            return;
        }

        if (WireLength.Text == null)
        {
            WireLength.Text = "1";
        }
        if (!Double.TryParse(WireLength.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double wireLength))
        {
            WireLength.Text = "INVALID VALUE";
            WireLength.Foreground = Avalonia.Media.Brushes.Red;
            return;
        }

        if (PropagationRate.Text == null)
        {
            PropagationRate.Text = "7.5";
        }
        if (!Double.TryParse(PropagationRate.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double propagationRate))
        {
            PropagationRate.Text = "INVALID VALUE";
            PropagationRate.Foreground = Avalonia.Media.Brushes.Red;
            return;
        }

        try
        {
            CircuitExpression circuitExpression = new CircuitExpression
            (
                expression,
                internalDelay,
                inputCapacitance,
                driverResistance,
                wireLength,
                propagationRate
            );

            CircuitExpressions.Add(circuitExpression);

            if (Table.ItemsSource == null)
            {
                Table.ItemsSource = new ObservableCollection<CircuitExpression>();
            }

            ((ObservableCollection<CircuitExpression>)Table.ItemsSource).Add(circuitExpression);
            UpdateCircuitActionButtons();

            Clear_OnClick(sender, e);
        }
        catch (Exception ex)
        {
            Expression.Text = "ERROR: " + ex.Message;
            Expression.Foreground = Avalonia.Media.Brushes.Red;
        }
    }

    private void AddFromFile_OnClick(object sender, RoutedEventArgs e)
    {
    }

    private void DeleteRow_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button ||
        button.DataContext is not CircuitExpression expression)
        {
            return;
        }

        var additions =
            (ObservableCollection<CircuitExpression>)Table.ItemsSource!;

        if (additions.Remove(expression))
        {
            CircuitExpressions.Remove(expression);
            UpdateCircuitActionButtons();
        }
    }

    private void Clear_OnClick(object sender, RoutedEventArgs e)
    {
        Expression.Text = null;
        InternalDelay.Text = null;
        InputCapacitance.Text = null;
        OutputResistance.Text = null;
        WireLength.Text = null;
        PropagationRate.Text = null;

        Expression.Foreground = Avalonia.Media.Brushes.White;
        InternalDelay.Foreground = Avalonia.Media.Brushes.White;
        InputCapacitance.Foreground = Avalonia.Media.Brushes.White;
        OutputResistance.Foreground = Avalonia.Media.Brushes.White;
        WireLength.Foreground = Avalonia.Media.Brushes.White;
        PropagationRate.Foreground = Avalonia.Media.Brushes.White;
        UpdateParameterClearButton();
    }

    private void Run_OnClick(object sender, RoutedEventArgs e)
    {
    }

    private void Restart_OnClick(object sender, RoutedEventArgs e)
    {
        CircuitExpressions.Clear();
        CircuitExpressions = new List<CircuitExpression>();

        if (Table.ItemsSource == null)
        {
            Table.ItemsSource = new ObservableCollection<CircuitExpression>();
        }
        ((ObservableCollection<CircuitExpression>)Table.ItemsSource).Clear();
        UpdateCircuitActionButtons();
    }
}