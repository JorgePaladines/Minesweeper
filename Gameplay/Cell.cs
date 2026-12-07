using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gameplay
{
    internal class Cell
    {
        private CellStatus cellStatus;
        public bool hasMine;
        public int adjacentMines;
        private Tuple<int, int> position;

        public Cell(int col, int row)
        {
            cellStatus = CellStatus.Hidden;
            hasMine = false;
            adjacentMines = 0;
            position = Tuple.Create(col, row);
        }

        public Cell(CellStatus CellStatus, bool HasMine, int AdjacentMines, int col, int row)
        {
            cellStatus = CellStatus;
            hasMine = HasMine;
            adjacentMines = AdjacentMines;
            position = Tuple.Create(col, row);
        }

        public CellStatus Status
        {
            get { return cellStatus; }
            set { cellStatus = value; }
        }

        /// <summary>
        /// Places a mine at the current location.
        /// </summary>
        public void PlaceMine()
        {
            hasMine = true;
        }

        /// <summary>
        /// Returns the position (col,row) of this cell
        /// </summary>
        public Tuple<int, int> Position
        {
            get { return position; }
        }
    }
}
