namespace Helpers;

using System;
using System.Collections.Immutable;

/// <summary>
/// Test.
/// </summary>
public static class Test
{
    /// <summary>
    /// Do test.
    /// </summary>
    public static void DoTest()
    {
        while (true)
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.White;

            Console.Write("Enter a binary expression to test the parser: ");
            String? expression = Console.ReadLine();

            if (String.IsNullOrWhiteSpace(expression) == true)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Input is empty.");
                PressAnyKey();
                continue;
            }

            expression = expression.Replace(" ", String.Empty);
            expression = expression.Replace("\t", String.Empty);
            expression = expression.Replace("\n", String.Empty);
            expression = expression.Replace("\0", String.Empty);

            if (BinaryParser.IsAlphabet(expression) == false)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Input contains characters that are not allowed.");
                PressAnyKey();
                continue;
            }

            ImmutableArray<String>? validation = BinaryParser.ValidateSyntax(expression);

            if (validation == null)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("Input is valid!");
                PressAnyKey();
                continue;
            }

            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Input is invalid. Reasons:");
            Console.ForegroundColor = ConsoleColor.DarkRed;
            foreach (String error in validation)
            {
                Console.WriteLine(". " + error);
            }
            PressAnyKey();
        }
    }

    private static void PressAnyKey()
    {
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.Write("\nPress any key to continue...");
        Console.ReadKey();
    }
}