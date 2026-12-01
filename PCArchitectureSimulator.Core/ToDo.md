# Core Project TODO

## ECS entity management

- [ ] Implement `EntityManager.CreateLogicDevice(...)`.
- [ ] Implement `EntityManager.TryDeleteLogicDevice(uint)`.
- [ ] Implement `EntityManager.CreateWire(...)`.
- [ ] Implement `EntityManager.TryDeleteWire(uint)`.
- [ ] Define and enforce behavior for ID exhaustion and invalid or duplicate entity IDs.

## Simulation system

- [ ] Implement initialization method to check every entity and set starting events.
- [ ] Expose read-only states of the simulation.
- [ ] Expose "free nodes" (nodes that only have consumers) as modifiable.

## Savepoint system

- [ ] Define the `SavepointSystem`.
- [ ] Add savepoint creation from component dictionaries and entity groups.
- [ ] Add snapshot restore/load behavior using `CloneContext` and deep-clone guarantees.
- [ ] Track and manage a savepoint collection or history.
- [ ] Add validation and errors for invalid, missing, or stale savepoints.
- [ ] Decide whether savepoints affect only ECS state or also `SimulatorSystem.SimulationTime` and pending events.