using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gameplay
{
    internal class Board
    {
        private bool populated;
        Cell[,] cells;
        int mines;

        public Board(int Width, int Height, int minesAmount)
        {
            cells = new Cell[Width, Height];
            InitializeBoard(Width, Height);
            mines = minesAmount;
            populated = false;
        }

        public bool IsPopulated
        {
            get { return populated; }
        }

        /// <summary>
        /// Initializes the game with empty cells
        /// </summary>
        /// <param name="width"></param>
        /// <param name="height"></param>
        private void InitializeBoard(int width, int height) {
            for (int col =0; col < width; col++) {
                for (int row =0; row < height; row++) {
                    cells[col, row] = new Cell(col, row);
                }
            }
        }

        /// <summary>
        /// Randomly place mines on the board and return the number of mines placed
        /// If a safe cell is provided (safeCol,safeRow) that cell will not receive a mine
        /// This is to ensure the player's first click is always safe
        /// After placement this method updates each cell's adjacent mine count
        /// </summary>
        /// <param name="safeCol">Column index to keep safe, or -1 to ignore</param>
        /// <param name="safeRow">Row index to keep safe, or -1 to ignore</param>
        public int PlaceMines(int safeCol = -1, int safeRow = -1)
        {
            int width = cells.GetLength(0);
            int height = cells.GetLength(1);
            int totalCells = width * height;

            // Ensure we don't try to place more mines than available cells (respecting safe cell)
            int maxPlaceable = totalCells - ((safeCol >= 0 && safeRow >= 0) ?1 :0);
            int minesToPlace = Math.Min(mines, Math.Max(0, maxPlaceable));

            Random rng = new Random();
            int placed =0;

            while (placed < minesToPlace)
            {
                int c = rng.Next(0, width);
                int r = rng.Next(0, height);

                // Skip safe cell if requested
                if (c == safeCol && r == safeRow) continue;

                Cell cell = cells[c, r];
                if (cell.hasMine) continue; // Already has a mine

                cell.PlaceMine();
                placed++;
            }

            populated = true;

            return minesToPlace;
        }

        /// <summary>
        /// Sets the status of the specified cell, and returns the updated cell
        /// </summary>
        /// <param name="col"></param>
        /// <param name="row"></param>
        /// <param name="cellStatus"></param>
        public Cell SetCellStatus(int col, int row, CellStatus cellStatus)
        {
            Cell cell = cells[col, row];
            cell.Status = cellStatus;
            return GetCell(col, row);
        }

        /// <summary>
        /// Use the provided Cell to count how many adjacent cells contain mines, and set that value in the Cell's adjacentMines property.
        /// </summary>
        /// <param name="cell"></param>
        /// <returns>The number of adjacent mines of that Cell</returns>
        public int CountAdjacentMines(Cell cell)
        {
            int adjacentMines =0;
            int col = cell.Position.Item1;
            int row = cell.Position.Item2;

            for (int dCol = -1; dCol <=1; dCol++) {
                for (int dRow = -1; dRow <=1; dRow++) {
                    if (dCol ==0 && dRow ==0) continue; // Skip the cell itself

                    int neighborCol = col + dCol;
                    int neighborRow = row + dRow;

                    if (neighborCol >=0 && neighborCol < cells.GetLength(0) && neighborRow >=0 && neighborRow < cells.GetLength(1))
                    {
                        if (cells[neighborCol, neighborRow].hasMine)
                        {
                            adjacentMines++;
                        }
                    }
                }
            }

            cell.adjacentMines = adjacentMines;
            return adjacentMines;
        }

        /// <summary>
        /// Returns the cell at the specified column and row
        /// </summary>
        /// <param name="col"></param>
        /// <param name="row"></param>
        /// <returns></returns>
        public Cell GetCell(int col, int row) {
            return cells[col, row];
        }
    }
}
