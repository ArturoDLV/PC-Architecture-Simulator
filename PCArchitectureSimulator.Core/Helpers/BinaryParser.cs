namespace Helpers;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;


/// <summary>
/// Provides methods for parsing and validating binary expressions used in the PC Architecture Simulator.
/// </summary>
public static class BinaryParser
{
    #region Alphabet

    /*
        The alphabet for logic expressions includes the following constant symbols,
            letters, and the state digits 0 through 3. Whitespace is not part of an expression.
    */

    /// <summary>
    /// Open parenthesis for grouping sub-expressions; must be closed by a matching GROUP_CLOSE.
    /// </summary>
    public const char GROUP_OPEN = '(';
    /// <summary>
    /// Close parenthesis for grouping sub-expressions; must match a preceding GROUP_OPEN.
    /// </summary>
    public const char GROUP_CLOSE = ')';
    /// <summary>
    /// Wire operator; connects a single operand to the next term in the expression.
    /// </summary>
    public const char OPERATOR_WIRE = '#'; // Single operand.
    /// <summary>
    /// Equals operator; separates the left expression from its output operand. Must appear exactly once in a valid expression.
    /// </summary>
    public const char OPERATOR_EQUALS = '='; // Double operand.
    /// <summary>
    /// Logical AND operator; combines two operands.
    /// </summary>
    public const char OPERATOR_AND = '*'; // Double operand.
    /// <summary>
    /// Logical NAND operator; combines two operands and negates the result.
    /// </summary>
    public const char OPERATOR_NAND = '.'; // Double operand.
    /// <summary>
    /// Logical OR operator; combines two operands.
    /// </summary>
    public const char OPERATOR_OR = '+'; // Double operand.
    /// <summary>
    /// Logical NOR operator; combines two operands and negates the result.
    /// </summary>
    public const char OPERATOR_NOR = '%'; // Double operand.
    /// <summary>
    /// Logical NOT operator; negates a single operand.
    /// </summary>
    public const char OPERATOR_NOT = '-'; // Single operand.
    /// <summary>
    /// Logical XOR operator; combines two operands.
    /// </summary>
    public const char OPERATOR_XOR = '^'; // Double operand.
    /// <summary>
    /// Logical XNOR operator; combines two operands and negates the result.
    /// </summary>
    public const char OPERATOR_XNOR = '~'; // Double operand.
    /// <summary>
    /// Logical BUFFER operator; passes a single operand through.
    /// </summary>
    public const char OPERATOR_BUFFER = '\''; // Single operand.

    private static int GetOperatorPrecedence(char Operator)
    {
        /*
            Parenthesis grouping are not operators but they are considered to have the highest precedence.
            Equals operators have the lowest precedence.
            This behavior is enforced by the logic, not by the precedence of the operators as defined in this function,
                and you should not add these cases to this function.
            
            Remaining operators have their precedence as follows:
        */

        switch (Operator)
        {
            case OPERATOR_WIRE:
            {
                return 6;
            }
            case OPERATOR_BUFFER:
            {
                return 5;
            }
            case OPERATOR_NOT:
            {
                return 4;
            }
            case OPERATOR_AND:
            case OPERATOR_NAND:
            {
                return 3;
            }
            case OPERATOR_XOR:
            case OPERATOR_XNOR:
            {
                return 2;
            }
            case OPERATOR_OR:
            case OPERATOR_NOR:
            {
                return 1;
            }
            default:
            {
                return -1;
            }
        }
    }

    private static bool IsSingleOperandOperator(char Operator)
    {
        switch (Operator)
        {
            case OPERATOR_WIRE:
            case OPERATOR_NOT:
            case OPERATOR_BUFFER:
            {
                return true;
            }
            default:
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Determines whether the given expression contains only valid characters from the defined alphabet.
    /// </summary>
    /// <param name="Expression"></param>
    /// <returns></returns>
    public static bool IsAlphabet(String Expression)
    {
        if (String.IsNullOrWhiteSpace(Expression) == true)
        {
            return false;
        }

        foreach (Char c in Expression)
        {
            if (Char.IsLetter(c) == true)
            {
                continue;
            }

            switch (c)
            {
                case GROUP_OPEN:
                case GROUP_CLOSE:
                case OPERATOR_WIRE:
                case OPERATOR_EQUALS:
                case OPERATOR_AND:
                case OPERATOR_NAND:
                case OPERATOR_OR:
                case OPERATOR_NOR:
                case OPERATOR_NOT:
                case OPERATOR_XOR:
                case OPERATOR_XNOR:
                case OPERATOR_BUFFER:
                case '0':
                case '1':
                case '2':
                case '3':
                    continue;
                default:
                {
                    return false;
                }
            }
        }

        return true;
    }

    #endregion

    #region Syntax

    // Each group keeps its own pending operators so malformed groups can be reported without stopping validation.
    private sealed class SyntaxContext
    {
        public readonly int OpeningPosition;
        public bool ExpectingOperand = true;
        public int PendingBinaryOperatorPosition = -1;
        public char PendingBinaryOperator;
        public int PendingSingleOperatorPosition = -1;
        public char PendingSingleOperator;
        public int LastTermEndPosition = -1;
        public bool HasContent;

        public SyntaxContext(int OpeningPosition)
        {
            this.OpeningPosition = OpeningPosition;
        }
    }

    /// <summary>
    /// Validates the syntax of a binary expression.
    /// Assumes the expression contains only valid characters.
    /// </summary>
    /// <param name="Expression">The expression to validate its syntax.</param>
    /// <returns>Null if the expression is syntactically valid, otherwise an array of error messages.</returns>
    public static ImmutableArray<String>? ValidateSyntax(String Expression)
    {
        /*
            Syntax rules:
            1. The expression must contain exactly one OPERATOR_EQUALS, outside all groups.
            2. Its left side is a nonempty expression; its right side is one or more letters only,
                representing an operand.
            3. The left side contains at least one operator so that the assigned value is evaluated.
            4. A letter sequence or a single digit from 0 to 3 is a constant logic operand.
            5. GROUP_OPEN and GROUP_CLOSE must be balanced; groups cannot be empty.
            6. OPERATOR_WIRE, OPERATOR_NOT, and OPERATOR_BUFFER are prefix-only operators.
            7. OPERATOR_AND, OPERATOR_NAND, OPERATOR_OR, OPERATOR_NOR, OPERATOR_XOR,
                and OPERATOR_XNOR are binary operators and require
                a completed term on the left and a valid term on the right.
            8. Adjacent operands or groups must be separated by a binary operator.
        */

        List<String> errors = new List<String>();
        List<int> equalsPositions = new List<int>();
        int length = Expression.Length;

        // Record every assignment separator so missing and extra '=' operators can all be reported.
        for (int i = 0; i < length; i++)
        {
            if (Expression[i] == OPERATOR_EQUALS)
            {
                equalsPositions.Add(i);
            }
        }

        if (equalsPositions.Count == 0)
        {
            errors.Add($"No '=' operator was found by the end of the expression (position {length + 1}); exactly one is required.");
        }
        else
        {
            for (int i = 1; i < equalsPositions.Count; i++)
            {
                errors.Add($"Unexpected additional '=' at position {equalsPositions[i] + 1}; exactly one is allowed.");
            }
        }

        int leftEnd;
        if (equalsPositions.Count > 0)
        {
            leftEnd = equalsPositions[0];
        }
        else
        {
            leftEnd = length;
        }

        bool hasOperator = false;
        Stack<SyntaxContext> contexts = new Stack<SyntaxContext>();
        contexts.Push(new SyntaxContext(-1));

        // Scan the left expression while preserving parser state after errors to collect further diagnostics.
        for (int i = 0; i < leftEnd; i++)
        {
            char c = Expression[i];
            SyntaxContext context = contexts.Peek();

            if (Char.IsLetter(c) == true)
            {
                int operandStart = i;
                while (i + 1 < leftEnd && Char.IsLetter(Expression[i + 1]) == true)
                {
                    i++;
                }

                context.HasContent = true;
                if (context.ExpectingOperand == false)
                {
                    errors.Add($"Unexpected operand at position {operandStart + 1} after a completed term ending at position {context.LastTermEndPosition}; expected a binary operator.");
                }
                else
                {
                    context.ExpectingOperand = false;
                    context.PendingBinaryOperatorPosition = -1;
                    context.PendingSingleOperatorPosition = -1;
                }

                context.LastTermEndPosition = i + 1;
                continue;
            }

            if (c >= '0' && c <= '9')
            {
                context.HasContent = true;
                if (c > '3')
                {
                    errors.Add($"Invalid numeric operand '{c}' at position {i + 1}; state operands must be one digit from 0 to 3.");
                    continue;
                }

                if (context.ExpectingOperand == false)
                {
                    errors.Add($"Unexpected operand '{c}' at position {i + 1} after a completed term ending at position {context.LastTermEndPosition}; expected a binary operator.");
                }
                else
                {
                    context.ExpectingOperand = false;
                    context.PendingBinaryOperatorPosition = -1;
                    context.PendingSingleOperatorPosition = -1;
                }

                context.LastTermEndPosition = i + 1;
                continue;
            }

            switch (c)
            {
                case GROUP_OPEN:
                {
                    context.HasContent = true;
                    if (context.ExpectingOperand == false)
                    {
                        errors.Add($"Unexpected group '(' at position {i + 1} after a completed term ending at position {context.LastTermEndPosition}; expected a binary operator.");
                    }

                    contexts.Push(new SyntaxContext(i + 1));
                    continue;
                }
                case GROUP_CLOSE:
                {
                    // Closing a group validates its pending term, then treats the group as one completed term.
                    if (contexts.Count == 1)
                    {
                        errors.Add($"Unmatched ')' at position {i + 1}; no group is open.");
                        continue;
                    }

                    context = contexts.Peek();
                    if (context.ExpectingOperand == true)
                    {
                        if (context.PendingBinaryOperatorPosition >= 0)
                        {
                            errors.Add($"Unexpected ')' at position {i + 1}; expected a right term for '{context.PendingBinaryOperator}' at position {context.PendingBinaryOperatorPosition}.");
                        }

                        if (context.PendingSingleOperatorPosition >= 0)
                        {
                            errors.Add($"Unexpected ')' at position {i + 1}; prefix operator '{context.PendingSingleOperator}' at position {context.PendingSingleOperatorPosition} has no operand before it.");
                        }

                        if (context.HasContent == false)
                        {
                            errors.Add($"Empty group: '(' at position {context.OpeningPosition} is immediately closed by ')' at position {i + 1}.");
                        }
                    }

                    contexts.Pop();
                    SyntaxContext parent = contexts.Peek();
                    parent.HasContent = true;
                    if (parent.ExpectingOperand == true)
                    {
                        parent.ExpectingOperand = false;
                        parent.PendingBinaryOperatorPosition = -1;
                        parent.PendingSingleOperatorPosition = -1;
                    }

                    parent.LastTermEndPosition = i + 1;
                    continue;
                }
                case OPERATOR_WIRE:
                case OPERATOR_NOT:
                case OPERATOR_BUFFER:
                {
                    hasOperator = true;
                    context.HasContent = true;

                    if (context.ExpectingOperand == false)
                    {
                        errors.Add($"Unexpected single-operand operator '{c}' at position {i + 1} after a completed term; it is prefix-only. Use a binary operator between terms.");
                        context.ExpectingOperand = true;
                        context.PendingBinaryOperatorPosition = -1;
                    }

                    context.PendingSingleOperator = c;
                    context.PendingSingleOperatorPosition = i + 1;
                    continue;
                }
                case OPERATOR_AND:
                case OPERATOR_NAND:
                case OPERATOR_OR:
                case OPERATOR_NOR:
                case OPERATOR_XOR:
                case OPERATOR_XNOR:
                {
                    hasOperator = true;
                    context.HasContent = true;

                    if (context.ExpectingOperand == true)
                    {
                        if (context.PendingBinaryOperatorPosition >= 0)
                        {
                            errors.Add($"Unexpected binary operator '{c}' at position {i + 1}; '{context.PendingBinaryOperator}' at position {context.PendingBinaryOperatorPosition} is still waiting for a right term.");
                        }
                        else if (context.PendingSingleOperatorPosition >= 0)
                        {
                            errors.Add($"Prefix operator '{context.PendingSingleOperator}' at position {context.PendingSingleOperatorPosition} has no operand before binary operator '{c}' at position {i + 1}.");
                            errors.Add($"Binary operator '{c}' at position {i + 1} has no completed operand or group to its left.");
                        }
                        else
                        {
                            errors.Add($"Binary operator '{c}' at position {i + 1} has no completed operand or group to its left.");
                        }
                    }

                    context.ExpectingOperand = true;
                    context.PendingBinaryOperator = c;
                    context.PendingBinaryOperatorPosition = i + 1;
                    context.PendingSingleOperatorPosition = -1;
                    continue;
                }
                default:
                {
                    context.HasContent = true;
                    errors.Add($"Expression contains invalid character '{c}' at position {i + 1}.");
                    continue;
                }
            }
        }

        int separatorPosition;
        if (equalsPositions.Count > 0)
        {
            separatorPosition = equalsPositions[0] + 1;
        }
        else
        {
            separatorPosition = length + 1;
        }

        // A separator inside an open group is invalid; later closing parentheses can still match those openings.
        if (equalsPositions.Count > 0 && contexts.Count > 1)
        {
            errors.Add($"The '=' at position {separatorPosition} is inside a group; it must separate the top-level expression from its output operand.");
        }

        List<int> unmatchedOpeningPositions = new List<int>();
        foreach (SyntaxContext context in contexts)
        {
            if (context.OpeningPosition > 0)
            {
                unmatchedOpeningPositions.Add(context.OpeningPosition);
            }
        }

        if (equalsPositions.Count > 0)
        {
            for (int i = equalsPositions[0] + 1; i < length && unmatchedOpeningPositions.Count > 0; i++)
            {
                if (Expression[i] == GROUP_CLOSE)
                {
                    unmatchedOpeningPositions.RemoveAt(0);
                }
            }
        }

        if (equalsPositions.Count > 0 && leftEnd == 0)
        {
            errors.Add($"Expected an expression before '=' at position {separatorPosition}.");
        }

        // Report unfinished operators in every active group, along with openings left unmatched at this boundary.
        foreach (SyntaxContext context in contexts)
        {
            if (context.ExpectingOperand == true)
            {
                if (context.PendingBinaryOperatorPosition >= 0)
                {
                    if (equalsPositions.Count > 0)
                    {
                        errors.Add($"Binary operator '{context.PendingBinaryOperator}' at position {context.PendingBinaryOperatorPosition} has no right term before '=' at position {separatorPosition}.");
                    }
                    else
                    {
                        errors.Add($"Binary operator '{context.PendingBinaryOperator}' at position {context.PendingBinaryOperatorPosition} has no right term before the end of the expression at position {separatorPosition}.");
                    }
                }

                if (context.PendingSingleOperatorPosition >= 0)
                {
                    if (equalsPositions.Count > 0)
                    {
                        errors.Add($"Prefix operator '{context.PendingSingleOperator}' at position {context.PendingSingleOperatorPosition} has no operand before '=' at position {separatorPosition}; expected a letter, state digit, or group.");
                    }
                    else
                    {
                        errors.Add($"Prefix operator '{context.PendingSingleOperator}' at position {context.PendingSingleOperatorPosition} has no operand before the end of the expression at position {separatorPosition}; expected a letter, state digit, or group.");
                    }
                }
            }
        }

        unmatchedOpeningPositions.Sort();
        foreach (int openingPosition in unmatchedOpeningPositions)
        {
            if (equalsPositions.Count > 0)
            {
                errors.Add($"Unmatched '(' at position {openingPosition}; no closing ')' was found before '=' at position {separatorPosition}.");
            }
            else
            {
                errors.Add($"Unmatched '(' at position {openingPosition}; no closing ')' was found by the end of the expression (position {separatorPosition}).");
            }
        }

        // The output target is exactly one letter operand; report every non-letter character after '='.
        bool outputIsEmpty = ((equalsPositions.Count > 0) &&
        ((equalsPositions[0] + 1 == length) ||
        (equalsPositions.Count > 1 && equalsPositions[equalsPositions.Count - 1] == length - 1)));

        if (outputIsEmpty == true)
        {
            errors.Add($"Expected a letter operand after '=' at position {length + 1}; found the end of the expression.");
        }
        else if (equalsPositions.Count > 0)
        {
            for (int i = equalsPositions[0] + 1; i < length; i++)
            {
                char c = Expression[i];
                if (Char.IsLetter(c) == true || c == OPERATOR_EQUALS)
                {
                    continue;
                }

                errors.Add($"Invalid output operand at position {i + 1}: expected letters only, found '{c}'.");
            }
        }

        // A syntactically valid bare value is not assignable unless an operator computed the result.
        if (leftEnd > 0 && hasOperator == false && equalsPositions.Count == 1)
        {
            errors.Add($"The expression before '=' at position {separatorPosition} is a bare operand; at least one operator is required before assigning its result.");
        }

        if (errors.Count == 0)
        {
            return null;
        }

        return ImmutableArray.CreateRange(errors);
    }

    #endregion

    #region Parsing

    /// <summary>
    /// Parses a binary expression into a postfix.
    /// Assumes the expression contains only valid characters and is syntactically valid.
    /// Run IsAlphabet and ValidateSyntax before calling this function to ensure the expression is valid.
    /// </summary>
    /// <param name="Expression">The valid expression to parse.</param>
    /// <returns>The list of strings that represent the postfix notation of the expression.</returns>
    public static List<String> Parse(String Expression)
    {
        Stack<String> stack = new Stack<String>();
        List<String> postfix = new List<String>();

        int length = Expression.Length;
        for(int i = 0; i < length; i++)
        {
            char c = Expression[i];

            // Operands
            if (Char.IsLetter(c) == true)
            {
                String token = c.ToString();

                for (int j = (i + 1); j < length; j++)
                {
                    char next = Expression[j];

                    if (Char.IsLetter(next) == false)
                    {
                        break;
                    }

                    token += next.ToString();
                    i = j;
                }
                
                postfix.Add(token);
                continue;
            }

            // Constants, operators and parenthesis
            switch(c)
            {
                case '0':
                case '1':
                case '2':
                case '3':
                {
                    postfix.Add(c.ToString());
                    continue;
                }
                case GROUP_OPEN:
                {
                    stack.Push(c.ToString());
                    continue;
                }
                case GROUP_CLOSE:
                {
                    while(stack.Count > 0 && stack.Peek() != GROUP_OPEN.ToString())
                    {
                        postfix.Add(stack.Pop());
                    }

                    stack.Pop();
                    continue;
                }
                case OPERATOR_EQUALS:
                {
                    while(stack.Count > 0)
                    {
                        postfix.Add(stack.Pop());
                    }

                    stack.Push(c.ToString());
                    continue;
                }
                default:
                {
                    int precedence = GetOperatorPrecedence(c);
                    
                    if (IsSingleOperandOperator(c) == false)
                    {
                        while (stack.Count > 0)
                        {
                            String top = stack.Peek();

                            if (top == GROUP_OPEN.ToString())
                            {
                                break;
                            }

                            int topPrecedence = GetOperatorPrecedence(top[0]);

                            if (topPrecedence >= precedence)
                            {
                                postfix.Add(stack.Pop());
                                continue;
                            }

                            break;
                        }
                    }

                    stack.Push(c.ToString());
                    continue;
                }
            }
        }

        while(stack.Count > 0)
        {
            postfix.Add(stack.Pop());
        }

        return postfix;
    }

    #endregion
}