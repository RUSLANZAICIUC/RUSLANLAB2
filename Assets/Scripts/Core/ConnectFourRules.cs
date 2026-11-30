using System;
using System.Collections.Generic;

namespace ConnectFour.Core
{
    /// <summary>
    /// Core Connect Four rules: valid move generation, move application, and terminal state detection.
    /// </summary>
    public static class ConnectFourRules
    {
        private static readonly int[] CenterOutColumnOrder = { 3, 2, 4, 1, 5, 0, 6 };

        /// <summary>
        /// Returns all valid column indices ordered from center outward.
        /// Returns an empty list if the game has already reached a terminal state.
        /// </summary>
        public static List<int> GetValidMoves(GameState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var validMoves = new List<int>(GameState.Columns);
            if (CheckTerminalState(state) != GameResult.Ongoing)
            {
                return validMoves;
            }

            for (int i = 0; i < CenterOutColumnOrder.Length; i++)
            {
                int col = CenterOutColumnOrder[i];
                if (state.GetDropRow(col) >= 0)
                {
                    validMoves.Add(col);
                }
            }

            return validMoves;
        }

        /// <summary>
        /// Applies a move in the specified column and returns the resulting GameState.
        /// Does not mutate the input state.
        /// </summary>
        public static GameState ApplyMove(GameState state, int column)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (column < 0 || column >= GameState.Columns)
            {
                throw new ArgumentOutOfRangeException(nameof(column), $"Column must be between 0 and {GameState.Columns - 1}.");
            }

            int dropRow = state.GetDropRow(column);
            if (dropRow < 0)
            {
                throw new InvalidOperationException($"Column {column} is already full.");
            }

            return state.WithMove(column, dropRow);
        }

        /// <summary>
        /// Checks whether the state is terminal (win for either player or draw).
        /// </summary>
        public static GameResult CheckTerminalState(GameState state)
        {
            return CheckTerminalState(state, out _);
        }

        /// <summary>
        /// Checks whether the state is terminal and outputs the four winning coordinates if a player won.
        /// </summary>
        public static GameResult CheckTerminalState(GameState state, out List<(int col, int row)> winningCells)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            winningCells = null;

            // Horizontal checks
            for (int row = 0; row < GameState.Rows; row++)
            {
                for (int col = 0; col <= GameState.Columns - 4; col++)
                {
                    if (CheckLine(state, col, row, 1, 0, out Player winner))
                    {
                        winningCells = BuildLineCoords(col, row, 1, 0);
                        return winner == Player.AI ? GameResult.AIWin : GameResult.HumanWin;
                    }
                }
            }

            // Vertical checks
            for (int col = 0; col < GameState.Columns; col++)
            {
                for (int row = 0; row <= GameState.Rows - 4; row++)
                {
                    if (CheckLine(state, col, row, 0, 1, out Player winner))
                    {
                        winningCells = BuildLineCoords(col, row, 0, 1);
                        return winner == Player.AI ? GameResult.AIWin : GameResult.HumanWin;
                    }
                }
            }

            // Ascending diagonal (/)
            for (int col = 0; col <= GameState.Columns - 4; col++)
            {
                for (int row = 0; row <= GameState.Rows - 4; row++)
                {
                    if (CheckLine(state, col, row, 1, 1, out Player winner))
                    {
                        winningCells = BuildLineCoords(col, row, 1, 1);
                        return winner == Player.AI ? GameResult.AIWin : GameResult.HumanWin;
                    }
                }
            }

            // Descending diagonal (\)
            for (int col = 0; col <= GameState.Columns - 4; col++)
            {
                for (int row = 3; row < GameState.Rows; row++)
                {
                    if (CheckLine(state, col, row, 1, -1, out Player winner))
                    {
                        winningCells = BuildLineCoords(col, row, 1, -1);
                        return winner == Player.AI ? GameResult.AIWin : GameResult.HumanWin;
                    }
                }
            }

            if (state.MoveCount >= GameState.TotalCells)
            {
                return GameResult.Draw;
            }

            return GameResult.Ongoing;
        }

        private static bool CheckLine(GameState state, int startCol, int startRow, int dCol, int dRow, out Player winner)
        {
            Player first = state.GetCell(startCol, startRow);
            if (first == Player.None)
            {
                winner = Player.None;
                return false;
            }

            for (int i = 1; i < 4; i++)
            {
                if (state.GetCell(startCol + i * dCol, startRow + i * dRow) != first)
                {
                    winner = Player.None;
                    return false;
                }
            }

            winner = first;
            return true;
        }

        private static List<(int col, int row)> BuildLineCoords(int startCol, int startRow, int dCol, int dRow)
        {
            var coords = new List<(int col, int row)>(4);
            for (int i = 0; i < 4; i++)
            {
                coords.Add((startCol + i * dCol, startRow + i * dRow));
            }

            return coords;
        }
    }
}
