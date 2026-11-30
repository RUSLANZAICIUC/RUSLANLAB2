using System;

namespace ConnectFour.Core
{
    /// <summary>
    /// Immutable-friendly representation of a 7x6 Connect Four game state.
    /// Row 0 is the bottom row; Row 5 is the top row.
    /// </summary>
    public sealed class GameState
    {
        public const int Columns = 7;
        public const int Rows = 6;
        public const int TotalCells = Columns * Rows;

        private readonly byte[] _cells;

        public Player CurrentTurn { get; private set; }
        public int MoveCount { get; private set; }
        public int LastMoveColumn { get; private set; }
        public int LastMoveRow { get; private set; }

        public GameState(Player startingPlayer = Player.Human)
        {
            _cells = new byte[TotalCells];
            CurrentTurn = startingPlayer;
            MoveCount = 0;
            LastMoveColumn = -1;
            LastMoveRow = -1;
        }

        private GameState(byte[] cells, Player currentTurn, int moveCount, int lastMoveColumn, int lastMoveRow)
        {
            _cells = cells;
            CurrentTurn = currentTurn;
            MoveCount = moveCount;
            LastMoveColumn = lastMoveColumn;
            LastMoveRow = lastMoveRow;
        }

        public Player GetCell(int column, int row)
        {
            if (column < 0 || column >= Columns || row < 0 || row >= Rows)
            {
                throw new ArgumentOutOfRangeException($"Invalid board coordinates ({column}, {row}).");
            }

            return (Player)_cells[row * Columns + column];
        }

        internal void SetCell(int column, int row, Player player)
        {
            _cells[row * Columns + column] = (byte)player;
        }

        /// <summary>
        /// Finds the lowest empty row index in the given column, or -1 if the column is full.
        /// </summary>
        public int GetDropRow(int column)
        {
            if (column < 0 || column >= Columns)
            {
                return -1;
            }

            for (int row = 0; row < Rows; row++)
            {
                if (_cells[row * Columns + column] == (byte)Player.None)
                {
                    return row;
                }
            }

            return -1;
        }

        /// <summary>
        /// Creates a deep copy of the game state.
        /// </summary>
        public GameState Clone()
        {
            byte[] copy = new byte[TotalCells];
            Buffer.BlockCopy(_cells, 0, copy, 0, TotalCells);
            return new GameState(copy, CurrentTurn, MoveCount, LastMoveColumn, LastMoveRow);
        }

        /// <summary>
        /// Produces the next state after placing CurrentTurn's disc in the target column.
        /// </summary>
        internal GameState WithMove(int column, int row)
        {
            GameState next = Clone();
            next.SetCell(column, row, CurrentTurn);
            next.MoveCount = MoveCount + 1;
            next.LastMoveColumn = column;
            next.LastMoveRow = row;
            next.CurrentTurn = CurrentTurn == Player.Human ? Player.AI : Player.Human;
            return next;
        }
    }
}
