# Core Project TODO

## Savepoint system

- [ ] Define the `SavepointSystem`.
- [ ] Add savepoint creation from component dictionaries and entity groups.
- [ ] Add snapshot restore/load behavior using `CloneContext` and deep-clone guarantees.
- [ ] Track and manage a savepoint collection or history.
- [ ] Add validation and errors for invalid, missing, or stale savepoints.
- [ ] Decide whether savepoints affect only ECS state or also `SimulatorSystem.SimulationTime` and pending events.