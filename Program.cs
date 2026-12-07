using System.Diagnostics;
using System.Text;
using System.Reflection;
using System.Threading;

// get access to classes in the Gameplay namespace w/o Gameplay.*
using Gameplay;
using Minesweeper;

class Program
{
    static void Main(string[] args)
    {
        // Set up console for UTF8 output & no cursor
        Encoding oldEncoding = Console.OutputEncoding;
        Console.OutputEncoding = Encoding.UTF8;
        Console.CursorVisible = false;

        // Initial difficulty selection
        int WIDTH, HEIGHT, MINES;
        PromptDifficulty(out WIDTH, out HEIGHT, out MINES);

        Game game = new Game(WIDTH, HEIGHT, MINES);
        Controls controls = new Controls(game);
        controls.PrintControls();

        // Main input loop: listen for controls and act on returned actions
        while (true)
        {
            var action = controls.ListenControls();
            if (action == ControlsAction.Quit) {
                break; // exit loop and restore console
            }
            else if (action == ControlsAction.PromptDifficulty)
            {
                // Ask user for difficulty
                PromptDifficulty(out WIDTH, out HEIGHT, out MINES);

                // Recreate game and controls with the new difficulty
                game = new Game(WIDTH, HEIGHT, MINES);
                controls = new Controls(game);
                controls.PrintControls();
            }

            Thread.Sleep(1); // Small sleep to avoid busy loop when ListenControls returns quickly
        }

        // Restore console to original settings
        Console.Clear();
        Console.CursorVisible = true;
        Console.OutputEncoding = oldEncoding;
    }

    /// <summary>
    /// Prompt the user to select a difficulty level and set WIDTH, HEIGHT and MINES accordingly
    /// </summary>
    /// <param name="WIDTH"></param>
    /// <param name="HEIGHT"></param>
    /// <param name="MINES"></param>
    static void PromptDifficulty(out int WIDTH, out int HEIGHT, out int MINES)
    {
        int choice = -1;
        while (choice <1 || choice >3)
        {
            Console.Clear();

            // Save original color and set up colors for each line
            var oldFg = Console.ForegroundColor;

            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write("✷");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write(" WELCOME TO MINESWEEPER FOR TD1 ");
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("✷");

            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("       By Jorge Paladines");
            Console.WriteLine("");

            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("Select difficulty level:");

            // Options with colors
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("1. Beginner: 9×9 - 10 mines");
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine("2. Intermediate: 16×16 - 40 mines");
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("3. Expert: 30×16 - 99 mines");
            Console.WriteLine();

            // Restore default color for the prompt instruction
            Console.ForegroundColor = oldFg;
            Console.WriteLine("Press 1, 2 or 3 to choose (Q/ESC to Quit)");

            // Read a single key press
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.D1 || key.Key == ConsoleKey.NumPad1)
                choice = 1;
            else if (key.Key == ConsoleKey.D2 || key.Key == ConsoleKey.NumPad2)
                choice = 2;
            else if (key.Key == ConsoleKey.D3 || key.Key == ConsoleKey.NumPad3)
                choice = 3;
            else if (key.Key == ConsoleKey.Q || key.Key == ConsoleKey.Escape)
            {
                Console.Clear();
                Console.WriteLine("Thank you for playing Minesweeper! Goodbye!");
                Environment.Exit(0);
            }

            // ensure we restore the original foreground color before next loop
            Console.ForegroundColor = oldFg;
        }

        switch (choice)
        {
            case 1:
                WIDTH = 9; HEIGHT = 9; MINES = 10;
                break;
            case 2:
                WIDTH = 16; HEIGHT = 16; MINES = 40;
                break;
            case 3:
                WIDTH = 30; HEIGHT = 16; MINES = 99;
                break;
            default:
                WIDTH = 9; HEIGHT = 9; MINES = 10;
                break;
        }
    }
}

