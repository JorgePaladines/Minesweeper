using System.Diagnostics;
using System.Threading;

namespace Gameplay
{
    class Game
    {
        public int BoardWidth { get; private set; }
        public int BoardHeight { get; private set; }

        private Board Board;

        private int revealedCellsCount = 0;
        

        // store initial mines so we can restart
        private int minesCount;
        private bool isLost = false;

        public Game(int width, int height, int numMines)
        {
            BoardWidth = width;
            BoardHeight = height;
            minesCount = numMines;

            Board = new Board(width, height, numMines);
        }

        /// <summary>
        /// Analyze the game board for win/loss conditions
        /// </summary>
        /// <returns>A status indicating whether the game should proceed</returns>
        public GameStatus Analyze() {
            // If revealedCellsCount equals total non-mine cells, player wins
            int totalCells = BoardWidth * BoardHeight;
            if (revealedCellsCount == totalCells - minesCount) {
                // Expose all mines when the player has won so UI can show them
                for (int c = 0; c < BoardWidth; c++) {
                    for (int r = 0; r < BoardHeight; r++) {
                        var cc = Board.GetCell(c, r);
                        if (cc.hasMine) {
                            cc.Status = CellStatus.Starred;
                        }
                    }
                }

                return GameStatus.Won; // Player wins
            }
            if (isLost)
            {
                return GameStatus.Lost; // Player loses
            }
            return GameStatus.InProgress; // Game continues
        }

        /// <summary>
        /// Flag the requested cell, which will mark a potential mine and prevent accidentally revealing
        /// Toggles between Hidden and Flagged
        /// </summary>
        /// <param name="col"></param>
        /// <param name="row"></param>
        public void Flag(int col, int row)
        {
            var cell = Board.GetCell(col, row);
            if (cell == null) return;

            if (cell.Status == CellStatus.Hidden)
            {
                Board.SetCellStatus(col, row, CellStatus.Flagged);
            }
            else if (cell.Status == CellStatus.Flagged)
            {
                Board.SetCellStatus(col, row, CellStatus.Hidden);
            }
            // do nothing for Revealed/Exposed/Invalid
        }

        /// <summary>
        /// Reveal the contents of the requested cell
        /// </summary>
        /// <param name="col"></param>
        /// <param name="row"></param>
        public void Reveal(int col, int row)
        {
            RevealRecursive(col, row);
        }

        /// <summary>
        /// Reveals the cell at the specified column and row, and recursively reveals adjacent cells if the revealed
        /// cell has no adjacent mines.
        /// </summary>
        private void RevealRecursive(int col, int row)
        {
            // Determine if this is the first time the player is revealing a cell
            if (Board.IsPopulated)
            {
                Cell cell = Board.GetCell(col, row); // Get Cell object

                // If the cell is already revealed or flagged, do nothing
                if (cell.Status == CellStatus.Revealed || cell.Status == CellStatus.Flagged || cell.Status == CellStatus.Exposed)
                    return;

                if (cell.hasMine)
                {
                    // Player hit a mine: expose this mine and all other mines, stop highlight
                    cell.Status = CellStatus.Exposed;
                    isLost = true;

                    // Expose all mines on the board
                    for (int c = 0; c < BoardWidth; c++) {
                        for (int r = 0; r < BoardHeight; r++) {
                            var cc = Board.GetCell(c, r);
                            if (cc.hasMine) {
                                cc.Status = CellStatus.Exposed;
                            }
                        }
                    }

                    return;
                }

                // Normal reveal
                cell.Status = CellStatus.Revealed; // Update status
                ++revealedCellsCount; // Increment revealed cells count
                int adjacentMines = CountAdjacent(col, row); // Count adjacent mines

                // If no adjacent mines, reveal surrounding cells recursively, only if they are still hidden
                if (adjacentMines > 0) return;

                for (int dCol = col - 1; dCol <= col + 1; dCol++) {
                    for (int dRow = row - 1; dRow <= row + 1; dRow++) {
                        // Skip out-of-bounds cells and the current cell
                        if (dCol < 0 || dCol >= BoardWidth || dRow < 0 || dRow >= BoardHeight || (dCol == col && dRow == row))
                            continue;

                        Cell adjacentCell = Board.GetCell(dCol, dRow);
                        if (adjacentCell.Status == CellStatus.Hidden) {
                            RevealRecursive(dCol, dRow);
                        }
                    }
                }

            }
            else // first reveal, so populate the board ensuring this cell is safe
            {
                Board.PlaceMines(col, row);
                RevealRecursive(col, row);
            }
        }

        /// <summary>
        /// Gets the status of the requested cell
        /// </summary>
        /// <param name="col"></param>
        /// <param name="row"></param>
        /// <returns></returns>
        public CellStatus GetStatus(int col, int row)
        {
            Cell cell = Board.GetCell(col, row);
            return cell.Status;
        }

        /// <summary>
        /// Get how many of the 8 adjacent cells (orthogonal or diagonal) contain a mine
        /// </summary>
        /// <param name="col"></param>
        /// <param name="row"></param>
        /// <returns>The number of adjacent cells containing mines</returns>
        public int CountAdjacent(int col, int row)
        {
            Cell cell = Board.GetCell(col, row);
            int adjacentMines = Board.CountAdjacentMines(cell);
            return adjacentMines;
        }
    }
}
