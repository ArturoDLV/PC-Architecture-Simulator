# Core Project TODO

## Build blockers

- [ ] Implement `CloneSelf(CloneContext)` for `ComponentLogic` so it implements `IComponent<ComponentLogic>`.
- [ ] Implement `CloneSelf(CloneContext)` for `ComponentInputs` so it implements `IComponent<ComponentInputs>`.
- [ ] Implement `CloneSelf(CloneContext)` for `ComponentOutputs` so it implements `IComponent<ComponentOutputs>`.
- [ ] Implement `CloneSelf(CloneContext)` for `ComponentDelay` so it implements `IComponent<ComponentDelay>`.
- [ ] Restore a successful Core build with:
  `dotnet build "PCArchitectureSimulator.Core\PCArchitectureSimulator.Core.csproj" --no-restore`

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

## ECS cloning

- [ ] Add constructors or initialization logic for `ComponentInputs` and `ComponentOutputs`; their `ImmutableArray<Node>` fields are currently uninitialized.
- [ ] Implement deep cloning for `ComponentInputs`: clone each `Node` and preserve node sharing within the clone context.
- [ ] Implement deep cloning for `ComponentOutputs`: clone each `Node` and preserve node sharing within the clone context.
- [ ] Implement cloning for `ComponentLogic`; since it contains immutable configuration and a delegate, create an equivalent instance with the same name, limits, output count, and mapping.
- [ ] Implement cloning for `ComponentDelay`, returning an equivalent delay and tolerance values.
- [ ] Verify that `ComponentDictionary.CloneSelf(...)` works with the final clone implementations for reference and value components.
- [ ] Validate component dictionaries against the reflection rules at both static initialization and dictionary mutation boundaries.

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

## Component validation

- [ ] Add validation for `ComponentInputs`, including null/invalid node arrays and whether input count matches the owning logic component.
- [ ] Add validation for `ComponentOutputs`, including null/invalid node arrays and whether output count matches the owning logic component.
- [ ] In `ComponentDelay`, reject `ulong.MaxValue` in the default constructor before `Delay + 1` overflows and correctly handle the default lower bound around small delays.
- [ ] In `ComponentDelay`, consider whether tolerance bounds represent `double` ratios or absolute picosecond offsets and document/enforce that contract consistently.
- [ ] In `ComponentLogic`, validate `MaxInputs >= MinInputs`, `OutputCount > 0`, and any mapping constraints for input/output span lengths.
- [ ] Validate `LogicMapping` output values and ensure mappings set every required output.
- [ ] Decide and implement the behavior for unknown or future `LogicState` enum values.