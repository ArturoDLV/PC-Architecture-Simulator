# Desktop: Avalonia

This project is the intended user-facing interface for the simulator. It uses Avalonia to provide a cross-platform desktop UI and references the Core project for expression parsing and circuit-expression validation.

The **Add From File** button imports an ordered JSON document with version `1` and an `expressions` array. **Write to File** exports the current additions in that same format, so exported files can be imported again. Each entry has an `expression` string and may optionally specify `internalDelay`, `inputCapacitance`, `driverResistance`, `wireLength`, and `propagationRate`. Omitted parameters use the same defaults as manual entry: `2000`, `5`, `30`, `1`, and `7.5`, respectively.

Example:

```json
{
  "version": 1,
  "expressions": [
    { "expression": "#SetWire=Set" },
    {
      "expression": "#ResetWire=Reset",
      "internalDelay": 2000,
      "inputCapacitance": 5,
      "driverResistance": 30,
      "wireLength": 1.0,
      "propagationRate": 7.5
    }
  ]
}
```

**Build and Simulate** opens a separate simulation window after building the listed expressions. It shows the expressions and their named nodes, lets you change input states, advance to the next event, and save or restore a simulation state by timestamp. The circuit layout is presented as expressions because the Core public API does not expose schematic topology.