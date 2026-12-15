using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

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
        WriteToFileButton.IsEnabled = hasCircuitElements;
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

        string expression = NormalizeExpression(Expression.Text);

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

    private async void AddFromFile_OnClick(object sender, RoutedEventArgs e)
    {
        if (!StorageProvider.CanOpen)
        {
            SetFileOperationStatus("This platform does not support opening files.");
            return;
        }

        try
        {
            IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Add circuit expressions from JSON",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("JSON circuit files")
                    {
                        Patterns = new[] { "*.json" }
                    }
                }
            });

            if (files.Count == 0)
            {
                return;
            }

            await using Stream stream = await files[0].OpenReadAsync();
            List<CircuitExpression> importedExpressions = await ReadCircuitFileAsync(stream);

            ObservableCollection<CircuitExpression> additions = GetCircuitAdditions();
            CircuitExpressions.AddRange(importedExpressions);
            foreach (CircuitExpression expression in importedExpressions)
            {
                additions.Add(expression);
            }

            UpdateCircuitActionButtons();
            SetFileOperationStatus($"Imported {importedExpressions.Count} expression(s) from {files[0].Name}.", false);
        }
        catch (JsonException ex)
        {
            SetFileOperationStatus($"The selected file contains invalid JSON: {ex.Message}");
        }
        catch (CircuitFileImportException ex)
        {
            SetFileOperationStatus($"Could not import the selected file: {ex.Message}");
        }
        catch (IOException ex)
        {
            SetFileOperationStatus($"Could not read the selected file: {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            SetFileOperationStatus($"Could not access the selected file: {ex.Message}");
        }
        catch (NotSupportedException ex)
        {
            SetFileOperationStatus($"Could not open the selected file: {ex.Message}");
        }
    }

    private async void WriteToFile_OnClick(object sender, RoutedEventArgs e)
    {
        if (!StorageProvider.CanSave)
        {
            SetFileOperationStatus("This platform does not support saving files.");
            return;
        }

        if (Table.ItemsSource is not ObservableCollection<CircuitExpression> additions ||
            additions.Count == 0)
        {
            UpdateCircuitActionButtons();
            return;
        }

        CircuitFile fileContents = CreateCircuitFile(additions);
        int expressionCount = additions.Count;

        try
        {
            FilePickerFileType jsonFileType = new FilePickerFileType("JSON circuit files")
            {
                Patterns = new[] { "*.json" }
            };

            IStorageFile? file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Write circuit expressions to JSON",
                SuggestedFileName = "circuit.json",
                DefaultExtension = "json",
                FileTypeChoices = new[] { jsonFileType },
                SuggestedFileType = jsonFileType
            });

            if (file == null)
            {
                return;
            }

            await using Stream stream = await file.OpenWriteAsync();
            await JsonSerializer.SerializeAsync(stream, fileContents, CircuitFileJsonOptions);
            await stream.FlushAsync();

            SetFileOperationStatus($"Wrote {expressionCount} expression(s) to {file.Name}.", false);
        }
        catch (JsonException ex)
        {
            SetFileOperationStatus($"Could not serialize the circuit file: {ex.Message}");
        }
        catch (IOException ex)
        {
            SetFileOperationStatus($"Could not write the selected file: {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            SetFileOperationStatus($"Could not access the selected file: {ex.Message}");
        }
        catch (NotSupportedException ex)
        {
            SetFileOperationStatus($"Could not save the selected file: {ex.Message}");
        }
    }

    private static CircuitFile CreateCircuitFile(ObservableCollection<CircuitExpression> additions)
    {
        List<CircuitFileEntry?> expressions = new List<CircuitFileEntry?>(additions.Count);
        foreach (CircuitExpression expression in additions)
        {
            expressions.Add(new CircuitFileEntry
            {
                Expression = expression.Expression,
                InternalDelay = expression.InternalDelay,
                InputCapacitance = expression.InputCapacitance,
                DriverResistance = expression.DriverResistance,
                WireLength = expression.WireLength,
                PropagationRate = expression.PropagationRate
            });
        }

        return new CircuitFile
        {
            Version = 1,
            Expressions = expressions
        };
    }

    private static readonly JsonSerializerOptions CircuitFileJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true
    };

    private static async Task<List<CircuitExpression>> ReadCircuitFileAsync(Stream stream)
    {
        CircuitFile? file = await JsonSerializer.DeserializeAsync<CircuitFile>(stream, CircuitFileJsonOptions);
        if (file == null)
        {
            throw new CircuitFileImportException("The JSON document must contain a circuit file object.");
        }

        if (file.Version != 1)
        {
            throw new CircuitFileImportException($"Unsupported or missing file version '{file.Version}'. Expected version 1.");
        }

        if (file.Expressions == null || file.Expressions.Count == 0)
        {
            throw new CircuitFileImportException("The file must contain at least one expression.");
        }

        List<CircuitExpression> importedExpressions = new List<CircuitExpression>(file.Expressions.Count);
        for (int i = 0; i < file.Expressions.Count; i++)
        {
            CircuitFileEntry? entry = file.Expressions[i];
            if (entry == null)
            {
                throw new CircuitFileImportException($"Expression {i + 1} must be an object.");
            }

            if (String.IsNullOrWhiteSpace(entry.Expression))
            {
                throw new CircuitFileImportException($"Expression {i + 1} is missing its expression text.");
            }

            string expression = NormalizeExpression(entry.Expression);
            if (expression.Length == 0)
            {
                throw new CircuitFileImportException($"Expression {i + 1} cannot be empty.");
            }

            try
            {
                importedExpressions.Add(new CircuitExpression(
                    expression,
                    entry.InternalDelay ?? 2000,
                    entry.InputCapacitance ?? 5,
                    entry.DriverResistance ?? 30,
                    entry.WireLength ?? 1,
                    entry.PropagationRate ?? 7.5));
            }
            catch (ArgumentException ex)
            {
                throw new CircuitFileImportException($"Expression {i + 1}: {ex.Message}", ex);
            }
        }

        return importedExpressions;
    }

    private static string NormalizeExpression(string expression)
    {
        return expression
            .Replace(" ", String.Empty)
            .Replace("\t", String.Empty)
            .Replace("\n", String.Empty)
            .Replace("\0", String.Empty);
    }

    private ObservableCollection<CircuitExpression> GetCircuitAdditions()
    {
        if (Table.ItemsSource is ObservableCollection<CircuitExpression> additions)
        {
            return additions;
        }

        additions = new ObservableCollection<CircuitExpression>();
        Table.ItemsSource = additions;
        return additions;
    }

    private void SetFileOperationStatus(string message, bool isError = true)
    {
        FileOperationStatusText.Text = message;
        FileOperationStatusText.Foreground = isError
            ? Avalonia.Media.Brushes.Tomato
            : Avalonia.Media.Brushes.LightGreen;
        FileOperationStatusText.IsVisible = !String.IsNullOrWhiteSpace(message);
    }

    private sealed class CircuitFile
    {
        public CircuitFile()
        {
        }

        [JsonPropertyName("version")]
        public int Version { get; init; }

        [JsonPropertyName("expressions")]
        public List<CircuitFileEntry?>? Expressions { get; init; }
    }

    private sealed class CircuitFileEntry
    {
        public CircuitFileEntry()
        {
        }

        [JsonPropertyName("expression")]
        public string? Expression { get; init; }

        [JsonPropertyName("internalDelay")]
        public uint? InternalDelay { get; init; }

        [JsonPropertyName("inputCapacitance")]
        public uint? InputCapacitance { get; init; }

        [JsonPropertyName("driverResistance")]
        public uint? DriverResistance { get; init; }

        [JsonPropertyName("wireLength")]
        public double? WireLength { get; init; }

        [JsonPropertyName("propagationRate")]
        public double? PropagationRate { get; init; }
    }

    private sealed class CircuitFileImportException : Exception
    {
        public CircuitFileImportException(string message)
            : base(message)
        {
        }

        public CircuitFileImportException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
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
        try
        {
            CircuitInterface simulation = new CircuitInterface();
            foreach (CircuitExpression expression in CircuitExpressions)
            {
                simulation.AddToCircuit(expression);
            }

            simulation.BuildCircuit();
            new SimulationWindow(simulation, CircuitExpressions.ToArray()).Show(this);
        }
        catch (ArgumentException ex)
        {
            SetFileOperationStatus($"Could not build the circuit: {ex.Message}");
        }
        catch (InvalidOperationException ex)
        {
            SetFileOperationStatus($"Could not build the circuit: {ex.Message}");
        }
        catch (OverflowException ex)
        {
            SetFileOperationStatus($"Could not build the circuit: {ex.Message}");
        }
    }

    private void Restart_OnClick(object sender, RoutedEventArgs e)
    {
        CircuitExpressions.Clear();
        CircuitExpressions = new List<CircuitExpression>();

        GetCircuitAdditions().Clear();
        UpdateCircuitActionButtons();
        SetFileOperationStatus(String.Empty);
    }
}