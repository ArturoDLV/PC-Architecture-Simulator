namespace Builders;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;

using Helpers;
using DigitalLogicConcepts;
using ECSComponents;
using ECSEntities;
using ECSSystems;

internal sealed class CircuitBuilder
{
    private readonly ComponentDictionary Components;
    private readonly EntityManager EntityManager;
    private readonly Dictionary<String, Node> Nodes;
    private uint NextNodeId;
    private readonly List<IComponentBuilder> ComponentBuilders;
    private bool IsBuilt;

    public CircuitBuilder()
    {
        this.Nodes = new Dictionary<String, Node>();
        this.Components = new ComponentDictionary();
        this.EntityManager = new EntityManager(Components);
        this.NextNodeId = 0;
        this.ComponentBuilders = new List<IComponentBuilder>();
        this.IsBuilt = false;
    }

    public void AddToCircuit(List<String> PostfixExpression, uint InternalDelay, uint InputCapacitance, uint DriverResistance, double WireLength, double PropagationRate)
    {
        if (IsBuilt == true)
        {
            throw new InvalidOperationException("Circuit has already been built. Cannot add more components.");
        }

        Stack<String> operators = new Stack<string>();

        for (int i = 0; i < PostfixExpression.Count; i++)
        {
            String token = PostfixExpression[i];

            if (Char.IsLetter(token[0]) == true)
            {
                operators.Push(token);

                if (Nodes.ContainsKey(token) == false)
                {
                    Node node = new Node(NextNodeId, token);
                    NextNodeId++;
                    Nodes.Add(token, node);
                }

                continue;
            }

            Char op = token[0];

            if (Char.IsNumber(op) == true)
            {
                LogicState state = (LogicState)((int)op - (int)'0');

                String constant = NextNodeId.ToString(CultureInfo.InvariantCulture);
                Node node = new Node(NextNodeId, constant, state);
                node.DriverPins.Add(new OutputPin(ImmutableArray.Create([node]), null, state, false), state);
                NextNodeId++;

                Nodes.Add(constant, node);
                operators.Push(constant);

                continue;
            }

            switch (op)
            {
                case BinaryParser.OPERATOR_WIRE:
                {
                    String A = operators.Pop();

                    String Output = NextNodeId.ToString(CultureInfo.InvariantCulture);
                    Nodes.Add(Output, new Node(NextNodeId, Output));
                    NextNodeId++;
                    
                    operators.Push(Output);
                    ComponentBuilders.Add(new Wire(A, Output, WireLength, PropagationRate));
                    continue;
                }
                case BinaryParser.OPERATOR_BUFFER:
                case BinaryParser.OPERATOR_NOT:
                {
                    String A = operators.Pop();

                    String Output = NextNodeId.ToString(CultureInfo.InvariantCulture);
                    Nodes.Add(Output, new Node(NextNodeId, Output));
                    NextNodeId++;
                    
                    operators.Push(Output);
                    ComponentBuilders.Add(new SingleGate(op, A, Output, InternalDelay, InputCapacitance, DriverResistance));
                    continue;
                }
                case BinaryParser.OPERATOR_AND:
                case BinaryParser.OPERATOR_NAND:
                case BinaryParser.OPERATOR_XOR:
                case BinaryParser.OPERATOR_NOR:
                case BinaryParser.OPERATOR_OR:
                case BinaryParser.OPERATOR_XNOR:
                {
                    String A = operators.Pop();
                    String B = operators.Pop();

                    String Output = NextNodeId.ToString(CultureInfo.InvariantCulture);
                    Nodes.Add(Output, new Node(NextNodeId, Output));
                    NextNodeId++;
                    
                    operators.Push(Output);
                    ComponentBuilders.Add(new DoubleGate(op, A, B, Output, InternalDelay, InputCapacitance, DriverResistance));
                    continue;
                }
                case BinaryParser.OPERATOR_EQUALS:
                {
                    String target = operators.Pop();
                    String result = operators.Pop();

                    Nodes[result] = Nodes[target];

                    break;
                }
            }
        }
    }

    private interface IComponentBuilder{}

    private sealed class Wire : IComponentBuilder
    {
        public readonly String Input;
        public readonly String Output;
        public readonly double Length;
        public readonly double PropagationRate;

        public Wire(String Input, String Output, double Length, double PropagationRate)
        {
            this.Input = Input;
            this.Output = Output;
            this.Length = Length;
            this.PropagationRate = PropagationRate;
        }
    }

    private sealed class SingleGate : IComponentBuilder
    {
        public readonly char Type;
        public readonly String Input;
        public readonly String Output;
        public readonly uint InternalDelay;
        public readonly uint InputCapacitance;
        public readonly uint DriverResistance;


        public SingleGate(char Type, String Input, String Output, uint InternalDelay, uint InputCapacitance, uint DriverResistance)
        {
            this.Type = Type;
            this.Input = Input;
            this.Output = Output;
            this.InternalDelay = InternalDelay;
            this.InputCapacitance = InputCapacitance;
            this.DriverResistance = DriverResistance;
        }
    }

    private sealed class DoubleGate : IComponentBuilder
    {
        public readonly char Type;
        public readonly String InputA;
        public readonly String InputB;
        public readonly String Output;
        public readonly uint InternalDelay;
        public readonly uint InputCapacitance;
        public readonly uint DriverResistance;

        public DoubleGate(char Type, String InputA, String InputB, String Output, uint InternalDelay, uint InputCapacitance, uint DriverResistance)
        {
            this.Type = Type;
            this.InputA = InputA;
            this.InputB = InputB;
            this.Output = Output;
            this.InternalDelay = InternalDelay;
            this.InputCapacitance = InputCapacitance;
            this.DriverResistance = DriverResistance;
        }
    }

    public SimulatorSystem BuildCircuit()
    {
        if (IsBuilt == true)
        {
            throw new InvalidOperationException("Circuit has already been built. Cannot build again.");
        }

        foreach (IComponentBuilder builder in ComponentBuilders)
        {
            switch (builder)
            {
                case Wire wire:
                {
                    MakeWire(wire);
                    continue;
                }
                case SingleGate singleGate:
                {
                    MakeSingleGate(singleGate);
                    continue;
                }
                case DoubleGate doubleGate:
                {
                    MakeDoubleGate(doubleGate);
                    continue;
                }
            }
        }

        IsBuilt = true;

        Dictionary<uint, Node> simulationNodes = new Dictionary<uint, Node>();
        foreach (Node node in Nodes.Values)
        {
            if (simulationNodes.ContainsKey(node.ID) == true)
            {
                continue;
            }

            simulationNodes.Add(node.ID, node);
        }

        return new SimulatorSystem(simulationNodes, Components, EntityManager.GetEntities());
    }

    private void MakeWire(Wire Wire)
    {
        Node inputNode = Nodes[Wire.Input];
        Node outputNode = Nodes[Wire.Output];

        InputPin inputPin = new InputPin(inputNode, null);
        OutputPin outputPin = new OutputPin(ImmutableArray.Create([outputNode]), null);

        EntityManager.CreateWire(Wire.Length, inputPin, outputPin, Wire.PropagationRate);
    }

    private void MakeSingleGate(SingleGate SingleGate)
    {
        Node inputNode = Nodes[SingleGate.Input];
        Node outputNode = Nodes[SingleGate.Output];

        InputPin inputPin = new InputPin(inputNode, SingleGate.InputCapacitance);
        OutputPin outputPin = new OutputPin(ImmutableArray.Create([outputNode]), SingleGate.DriverResistance);

        ComponentInputs inputs = new ComponentInputs(ImmutableArray.Create([inputPin]), SingleGate.InternalDelay);
        ComponentOutputs outputs = new ComponentOutputs(ImmutableArray.Create([outputPin]));

        ComponentLogic logic;
        switch (SingleGate.Type)
        {
            case BinaryParser.OPERATOR_BUFFER:
            {
                logic = LogicFunctions.BUFFER;
                break;
            }
            case BinaryParser.OPERATOR_NOT:
            {
                logic = LogicFunctions.NOT;
                break;
            }
            default:
            {
                throw new InvalidOperationException("Invalid single gate type.");
            }
        }

        EntityManager.CreateLogicDevice(inputs, outputs, logic);
    }

    private void MakeDoubleGate(DoubleGate DoubleGate)
    {
        Node inputNodeA = Nodes[DoubleGate.InputA];
        Node inputNodeB = Nodes[DoubleGate.InputB];
        Node outputNode = Nodes[DoubleGate.Output];

        InputPin inputPinA = new InputPin(inputNodeA, DoubleGate.InputCapacitance);
        InputPin inputPinB = new InputPin(inputNodeB, DoubleGate.InputCapacitance);
        OutputPin outputPin = new OutputPin(ImmutableArray.Create([outputNode]), DoubleGate.DriverResistance);

        ComponentInputs inputs = new ComponentInputs(ImmutableArray.Create([inputPinA, inputPinB]), DoubleGate.InternalDelay);
        ComponentOutputs outputs = new ComponentOutputs(ImmutableArray.Create([outputPin]));

        ComponentLogic logic;
        switch (DoubleGate.Type)
        {
            case BinaryParser.OPERATOR_AND:
            {
                logic = LogicFunctions.AND;
                break;
            }
            case BinaryParser.OPERATOR_NAND:
            {
                logic = LogicFunctions.NAND;
                break;
            }
            case BinaryParser.OPERATOR_XOR:
            {
                logic = LogicFunctions.XOR;
                break;
            }
            case BinaryParser.OPERATOR_XNOR:
            {
                logic = LogicFunctions.XNOR;
                break;
            }
            case BinaryParser.OPERATOR_OR:
            {
                logic = LogicFunctions.OR;
                break;
            }
            case BinaryParser.OPERATOR_NOR:
            {
                logic = LogicFunctions.NOR;
                break;
            }
            default:
            {
                throw new InvalidOperationException("Invalid double gate type.");
            }
        }

        EntityManager.CreateLogicDevice(inputs, outputs, logic);
    }
}