using Gameplay;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Minesweeper
{
    public enum ControlsAction
    {
        None,
        Quit,
        PromptDifficulty
    }

    internal class Controls
    {
        private Game game;

        private Tuple<int, int> cursorPosition = Tuple.Create(0, 0);

        // Highlighting timer and state
        private Timer highlightTimer;
        private bool highlightVisible = false;
        private readonly object renderLock = new object();

        // Counter timer (shows elapsed seconds,000-999)
        private Timer counterTimer;
        private int counter = 0;

        // Layout constants
        private const int LeftBorderOffset = 1;
        private const int TopBorderOffset = 0; 
        private const int CellWidth = 2;

        // Remember the default background so clearing highlights can restore it reliably
        private ConsoleColor defaultBackground = ConsoleColor.Black;

        public Controls(Game game)
        {
            this.game = game;

            // Draw the initial board UI (controls own all Console I/O)
            DrawBoardUI();

            // Start blinking highlighter at the initial cursor position
            highlightTimer = new Timer(_ => ToggleHighlight(), null, 500, 500);

            // Draw initial highlight
            DrawHighlight(cursorPosition.Item1, cursorPosition.Item2);
            highlightVisible = true;

            // Start counter timer (ticks every 1000ms)
            counter = 0;
            counterTimer = new Timer(CounterTick, null, 1000, 1000);
        }

        /// <summary>
        /// Displays the game controls and status messages on the console based on the current game state
        /// </summary>
        public void PrintControls() {
            int height = game.BoardHeight;
            int controlsY = TopBorderOffset + height + 2;
            try {
                Console.SetCursorPosition(0, Math.Max(controlsY, 0));
            }
            catch { Debug.Assert(false); }

            var oldBg = Console.BackgroundColor;
            var oldFg = Console.ForegroundColor;
            try
            {
                Console.BackgroundColor = defaultBackground;

                // If game is in progress, show movement and action controls in orange (approx DarkYellow)
                if (game.Analyze() == GameStatus.InProgress)
                {
                    Console.ForegroundColor = ConsoleColor.DarkYellow;
                    Console.WriteLine();
                    Console.Write("WASD/Arrows - Move Cursor\n");
                    Console.Write("<SPACE> - Select a Cell\n");
                    Console.Write("F - Flag Cell\n");
                    Console.Write("Q/<ESCAPE> - Quit Game\n");
                }
                else if (game.Analyze() == GameStatus.Won)
                {
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine();
                    Console.WriteLine("😎 You won!");

                    Console.ForegroundColor = ConsoleColor.DarkYellow;
                    Console.WriteLine();
                    Console.WriteLine("<SPACE> - Play again");
                    Console.WriteLine("Q/<ESCAPE> - Quit");
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine();
                    Console.WriteLine("😢 You lost!");

                    Console.ForegroundColor = ConsoleColor.DarkYellow;
                    Console.WriteLine();
                    Console.WriteLine("<SPACE> - Try again");
                    Console.WriteLine("Q/<ESCAPE> - Quit");
                }
            }
            finally
            {
                Console.ForegroundColor = oldFg;
                Console.BackgroundColor = oldBg;
            }
        }

        /// <summary>
        /// ListenControls now returns an action so the caller can perform resets or difficulty prompts
        /// </summary>
        /// <returns></returns>
        public ControlsAction ListenControls()
        {
            // inside input loop
            ConsoleKeyInfo keyInfo = Console.ReadKey(true);

            // If game has ended, accept Space to reset (prompt caller), allow Q/ESC to quit, ignore movement
            if (game.Analyze() != GameStatus.InProgress) {
                if (keyInfo.Key == ConsoleKey.Q || keyInfo.Key == ConsoleKey.Escape) {
                    return ControlsAction.Quit;
                }

                if (keyInfo.Key == ConsoleKey.Spacebar) {
                    // Signal caller to prompt for difficulty and recreate game
                    return ControlsAction.PromptDifficulty;
                }

                return ControlsAction.None;
            }

            switch (keyInfo.Key)
            {
                case ConsoleKey.LeftArrow:
                case ConsoleKey.A:
                    MoveCursor(-1, 0);
                    break;
                case ConsoleKey.RightArrow:
                case ConsoleKey.D:
                    MoveCursor(1, 0);
                    break;
                case ConsoleKey.UpArrow:
                case ConsoleKey.W:
                    MoveCursor(0, -1);
                    break;
                case ConsoleKey.DownArrow:
                case ConsoleKey.S:
                    MoveCursor(0, 1);
                    break;
                case ConsoleKey.Spacebar:
                    game.Reveal(cursorPosition.Item1, cursorPosition.Item2);
                    // Analyze game state first
                    var postRevealStatus = game.Analyze();

                    // Redraw whole board after reveal
                    DrawBoardUI();

                    // Redraw highlight on new board if still in progress
                    if (postRevealStatus == GameStatus.InProgress)
                    {
                        DrawHighlight(cursorPosition.Item1, cursorPosition.Item2);
                        highlightVisible = true;
                        PrintControls();
                    }
                    else
                    {
                        // Stop blinking and clear highlight when game ends
                        try {
                            highlightTimer?.Change(Timeout.Infinite, Timeout.Infinite);
                        } catch {
                            Debug.Assert(false);
                        }
                        if (highlightVisible) {
                            ClearHighlight(cursorPosition.Item1, cursorPosition.Item2);
                            highlightVisible = false;
                        }

                        // Stop counter so player can inspect the final time
                        try { counterTimer?.Change(Timeout.Infinite, Timeout.Infinite); } catch { }

                        PrintControls();
                    }

                    return ControlsAction.None;
                case ConsoleKey.F:
                    game.Flag(cursorPosition.Item1, cursorPosition.Item2);
                    var postFlagStatus = game.Analyze();
                    DrawBoardUI();
                    DrawHighlight(cursorPosition.Item1, cursorPosition.Item2);
                    highlightVisible = true;
                    PrintControls();
                    break;
                case ConsoleKey.Q:
                case ConsoleKey.Escape:
                    return ControlsAction.Quit;
            }

            return ControlsAction.None;
        }

        /// <summary>
        /// Moves the cursor by the specified column and row deltas, ensuring the new position remains within the game board boundaries
        /// </summary>
        /// <param name="deltaCol">The number of columns to move the cursor. Positive values move the cursor to the right, and negative values
        /// move it to the left</param>
        /// <param name="deltaRow">The number of rows to move the cursor. Positive values move the cursor downward, and negative values move it
        /// upward</param>
        private void MoveCursor(int deltaCol, int deltaRow)
        {
            // Don't move if game ended
            if (game.Analyze() != GameStatus.InProgress) return;

            lock (renderLock) {
                int prevCol = cursorPosition.Item1;
                int prevRow = cursorPosition.Item2;

                int nCol = Math.Clamp(prevCol + deltaCol, 0, game.BoardWidth - 1);
                int nRow = Math.Clamp(prevRow + deltaRow, 0, game.BoardHeight - 1);

                // Clear current highlight if visible
                if (highlightVisible) {
                    ClearHighlight(prevCol, prevRow);
                    highlightVisible = false;
                }

                // Update cursor position
                cursorPosition = Tuple.Create(nCol, nRow);

                // Draw highlight at new position
                DrawHighlight(nCol, nRow);
                highlightVisible = true;
            }
        }

        /// <summary>
        /// Toggles the visibility of the highlight at the current cursor position
        /// </summary>
        private void ToggleHighlight()
        {
            try
            {
                // do nothing when not in progress
                if (game.Analyze() != GameStatus.InProgress) return;

                // Ensure only one thread manipulates console at a time
                lock (renderLock)
                {
                    int col = cursorPosition.Item1;
                    int row = cursorPosition.Item2;

                    if (highlightVisible)
                    {
                        ClearHighlight(col, row);
                        highlightVisible = false;
                    }
                    else
                    {
                        DrawHighlight(col, row);
                        highlightVisible = true;
                    }
                }
            }
            catch { /* ignore exceptions */ }
        }

        /// <summary>
        /// Draws the highlight at the specified column and row
        /// </summary>
        /// <param name="col"></param>
        /// <param name="row"></param>
        private void DrawHighlight(int col, int row)
        {
            int x = LeftBorderOffset + (col * CellWidth);
            int y = TopBorderOffset + 1 + row; // account for top border line when positioning cells

            var oldBg = Console.BackgroundColor;
            try
            {
                // Ensure only one thread manipulates console at a time
                lock (renderLock)
                {
                    Console.SetCursorPosition(x, y);
                    Console.BackgroundColor = ConsoleColor.DarkGray; // highlight color
                    RenderCellAt(col, row, highlighted: true);
                    Console.Write(' ');
                    // restore the background we had before highlighting
                    Console.BackgroundColor = oldBg;
                }
            }
            catch { /* ignore exceptions */ }
        }

        /// <summary>
        /// Clear the highlight at the specified column and row
        /// </summary>
        /// <param name="col"></param>
        /// <param name="row"></param>
        private void ClearHighlight(int col, int row)
        {
            int x = LeftBorderOffset + (col * CellWidth);
            int y = TopBorderOffset + 1 + row; // account for top border

            var oldBg = Console.BackgroundColor;
            try
            {
                // Ensure only one thread manipulates console at a time
                lock (renderLock)
                {
                    Console.SetCursorPosition(x, y);
                    // Restore default background before redrawing the cell
                    Console.BackgroundColor = defaultBackground;
                    RenderCellAt(col, row, highlighted: false);
                    Console.Write(' ');
                    // restore previous background
                    Console.BackgroundColor = oldBg;
                }
            }
            catch { /* ignore exceptions */ }
        }

        /// <summary>
        /// Draw the full board UI (borders and cells). Controls owns all console rendering
        /// </summary>
        private void DrawBoardUI()
        {
            // Ensure only one thread manipulates console at a time
            lock (renderLock)
            {
                Console.Clear();

                int width = game.BoardWidth;
                int height = game.BoardHeight;

                // Remember the default background used at draw time
                defaultBackground = Console.BackgroundColor;

                // Top border
                Console.SetCursorPosition(0, 0);
                Console.Write('┌');
                for (int c = 0; c < width; c++) Console.Write("──");
                Console.WriteLine("─┐");

                // Rows with side borders
                for (int row = 0; row < height; row++)
                {
                    Console.Write('│');
                    for (int col = 0; col < width; col++)
                    {
                        RenderCellAt(col, row, highlighted: false);
                    }
                    Console.WriteLine(" │");
                }

                // Bottom border
                Console.Write('└');
                for (int c = 0; c < width; c++) Console.Write("──");
                Console.WriteLine("─┘");

                // Draw the current counter so it appears immediately after a redraw
                DrawCounter();
            }
        }

        /// <summary>
        /// Render the cell at the given coordinates using only the public Game API
        /// </summary>
        /// <param name="col"></param>
        /// <param name="row"></param>
        /// <param name="highlighted"></param>
        private void RenderCellAt(int col, int row, bool highlighted)
        {
            var status = game.GetStatus(col, row);
            var originalFg = Console.ForegroundColor;
            var originalBg = Console.BackgroundColor;

            try
            {
                switch (status)
                {
                    case CellStatus.Hidden:
                        Console.ForegroundColor = originalFg;
                        Console.Write(" ■");
                        break;
                    case CellStatus.Flagged:
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.Write(" ⚑");
                        break;
                    case CellStatus.Starred:
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.Write(" ★");
                        break;
                    case CellStatus.Revealed:
                        // Use CountAdjacent to get the number to display
                        int adjacent = game.CountAdjacent(col, row);
                        if (adjacent > 0)
                        {
                            switch (adjacent)
                            {
                                case 1:
                                    Console.ForegroundColor = ConsoleColor.Blue;
                                    break;
                                case 2:
                                    Console.ForegroundColor = ConsoleColor.Green;
                                    break;
                                case 3:
                                    Console.ForegroundColor = ConsoleColor.DarkYellow;
                                    break;
                                case 4:
                                    Console.ForegroundColor = ConsoleColor.Magenta;
                                    break;
                                case 5:
                                    Console.ForegroundColor = ConsoleColor.Yellow;
                                    break;
                                case 6:
                                    Console.ForegroundColor = ConsoleColor.Cyan;
                                    break;
                                case 7:
                                    Console.ForegroundColor = ConsoleColor.DarkMagenta;
                                    break;
                                case 8:
                                    Console.ForegroundColor = ConsoleColor.DarkRed;
                                    break;
                                default:
                                    Console.ForegroundColor = originalFg;
                                    break;
                            }
                            Console.Write($" {adjacent}");
                        }
                        else
                        {
                            Console.ForegroundColor = originalFg;
                            Console.Write("  ");
                        }
                        break;
                    case CellStatus.Exposed:
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.Write(" ✷");
                        break;
                    default:
                        Console.ForegroundColor = originalFg;
                        Console.Write("  ");
                        break;
                }
            }
            finally
            {
                Console.ForegroundColor = originalFg;
                Console.BackgroundColor = originalBg;
            }
        }

        // Timer callback: increment counter and redraw it (runs on threadpool thread)
        private void CounterTick(object? state)
        {
            try
            {
                if (game.Analyze() != GameStatus.InProgress) return;

                lock (renderLock)
                {
                    counter = Math.Min(999, counter + 1);
                    DrawCounter();
                }
            }
            catch { /* ignore exceptions */ }
        }

        // Draws the 3-digit zero-padded counter at a fixed position to the right of the board
        private void DrawCounter()
        {
            // Position: Right of the board (after all cells because it's easier to render on this position)
            int x = LeftBorderOffset + (game.BoardWidth * CellWidth) + 3;
            int y = TopBorderOffset; // top line

            var oldFg = Console.ForegroundColor;
            var oldBg = Console.BackgroundColor;
            int oldLeft = 0, oldTop = 0;
            try
            {
                try { oldLeft = Console.CursorLeft; oldTop = Console.CursorTop; } catch { }
                Console.SetCursorPosition(x, y);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.BackgroundColor = defaultBackground;
                Console.Write(counter.ToString("D3"));
            }
            catch { }
            finally
            {
                Console.ForegroundColor = oldFg;
                Console.BackgroundColor = oldBg;
                try { Console.SetCursorPosition(oldLeft, oldTop); } catch { }
            }
        }
    }
}
