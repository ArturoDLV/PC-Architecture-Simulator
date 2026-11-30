# Core Project TODO

## ECS entity management

- [ ] Implement `EntityManager.CreateLogicDevice(...)`.
  - Allocate an ID, preferably by reusing an ID from `FreedIDs` before incrementing `NextID`.
  - Add the entity ID to `EntityGroups.LogicDevices`.
  - Store the supplied delay, input nodes, output nodes, and logic component in `ComponentDictionary`.
- [ ] Implement `EntityManager.TryDeleteLogicDevice(uint)`.
  - Remove the entity and all of its component entries safely.
  - Return `true` only for an existing entity.
  - Add the released ID to `FreedIDs`.
- [ ] Implement `EntityManager.CreateWire(...)`.
  - Allocate a wire ID and add it to `EntityGroups.Wires`.
  - Validate the wire length and propagation rate.
  - Store wire input/output node components in `ComponentDictionary`.
- [ ] Implement `EntityManager.TryDeleteWire(uint)`.
  - Remove the wire and all of its component entries safely.
  - Return `true` only for an existing wire.
  - Add the released ID to `FreedIDs`.
- [ ] Define and enforce behavior for ID exhaustion and invalid or duplicate entity IDs.

## Simulation system

- [ ] Implement signal scheduling and event processing in `SimulatorSystem`.
- [ ] Implement the event queue types and priority semantics beyond the existing `PriorityQueue<List<SignalEvent>, ulong>` field.
- [ ] Keep `PriorityQueue` event entries and the `SimulationTime` invariant consistent on savepoint/snapshot and clone operations.

## Savepoint system

- [ ] Define the `SavepointSystem`.
- [ ] Add savepoint creation from component dictionaries and entity groups.
- [ ] Add snapshot restore/load behavior using `CloneContext` and deep-clone guarantees.
- [ ] Track and manage a savepoint collection or history.
- [ ] Add validation and errors for invalid, missing, or stale savepoints.
- [ ] Decide whether savepoints affect only ECS state or also `SimulatorSystem.SimulationTime` and pending events.

## Nodes

- [ ] Decide what should happen when a node has multiple drivers and implement it. Currently no node allows more than a driver.