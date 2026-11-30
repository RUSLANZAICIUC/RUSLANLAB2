using System;
using System.Collections.Generic;

namespace ConnectFour.Core
{
    public readonly struct ColumnEvaluation
    {
        public readonly int Column;
        public readonly int Score;

        public ColumnEvaluation(int column, int score)
        {
            Column = column;
            Score = score;
        }
    }

    /// <summary>
    /// Minimax AI player for 7x6 Connect Four with heuristic position evaluation.
    /// </summary>
    public sealed class MinimaxAI
    {
        public const int WinScore = 100000;
        public const int DefaultDepth = 4;

        private int _nodesEvaluated;

        /// <summary>
        /// Chooses the best column for the AI in the given state using Minimax up to the given depth.
        /// Returns -1 if no valid moves exist.
        /// </summary>
        public int ChooseBestMove(GameState state, int depth = DefaultDepth)
        {
            return ChooseBestMove(state, depth, out _, out _);
        }

        /// <summary>
        /// Chooses the best column for the AI and reports search telemetry (node count and per-column scores).
        /// </summary>
        public int ChooseBestMove(
            GameState state,
            int depth,
            out int nodesEvaluated,
            out List<ColumnEvaluation> columnScores)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            int effectiveDepth = Math.Max(1, depth);
            _nodesEvaluated = 0;
            columnScores = new List<ColumnEvaluation>(GameState.Columns);

            List<int> validMoves = ConnectFourRules.GetValidMoves(state);
            if (validMoves.Count == 0)
            {
                nodesEvaluated = 0;
                return -1;
            }

            bool aiIsMaximizing = state.CurrentTurn == Player.AI;
            int bestColumn = validMoves[0];
            int bestScore = aiIsMaximizing ? int.MinValue : int.MaxValue;

            for (int i = 0; i < validMoves.Count; i++)
            {
                int col = validMoves[i];
                GameState nextState = ConnectFourRules.ApplyMove(state, col);
                int score = Minimax(nextState, effectiveDepth - 1, !aiIsMaximizing);

                columnScores.Add(new ColumnEvaluation(col, score));

                if (aiIsMaximizing)
                {
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestColumn = col;
                    }
                }
                else
                {
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestColumn = col;
                    }
                }
            }

            nodesEvaluated = _nodesEvaluated;
            return bestColumn;
        }

        /// <summary>
        /// Recursive Minimax algorithm.
        /// Maximizes score on AI turns (isMaximizing == true) and minimizes score on opponent turns.
        /// </summary>
        public int Minimax(GameState state, int depth, bool isMaximizing)
        {
            _nodesEvaluated++;

            GameResult terminal = ConnectFourRules.CheckTerminalState(state);
            if (terminal == GameResult.AIWin)
            {
                // Prefer faster wins by adding remaining depth.
                return WinScore + depth;
            }

            if (terminal == GameResult.HumanWin)
            {
                // Prefer delaying losses and strictly avoid immediate opponent wins.
                return -WinScore - depth;
            }

            if (terminal == GameResult.Draw)
            {
                return 0;
            }

            if (depth <= 0)
            {
                return Evaluate(state);
            }

            List<int> validMoves = ConnectFourRules.GetValidMoves(state);
            if (validMoves.Count == 0)
            {
                return Evaluate(state);
            }

            if (isMaximizing)
            {
                int maxScore = int.MinValue;
                for (int i = 0; i < validMoves.Count; i++)
                {
                    GameState nextState = ConnectFourRules.ApplyMove(state, validMoves[i]);
                    int score = Minimax(nextState, depth - 1, false);
                    if (score > maxScore)
                    {
                        maxScore = score;
                    }
                }

                return maxScore;
            }
            else
            {
                int minScore = int.MaxValue;
                for (int i = 0; i < validMoves.Count; i++)
                {
                    GameState nextState = ConnectFourRules.ApplyMove(state, validMoves[i]);
                    int score = Minimax(nextState, depth - 1, true);
                    if (score < minScore)
                    {
                        minScore = score;
                    }
                }

                return minScore;
            }
        }

        /// <summary>
        /// Heuristic evaluation function for non-terminal Connect Four states from the AI's perspective.
        /// Considers:
        /// - Terminal outcomes (win/loss/draw)
        /// - Center column control (col 3 and adjacent cols 2, 4)
        /// - Own 2-in-a-row and 3-in-a-row open windows
        /// - Blocking opponent's 2-in-a-row and 3-in-a-row threats
        /// </summary>
        public int Evaluate(GameState state)
        {
            GameResult terminal = ConnectFourRules.CheckTerminalState(state);
            if (terminal == GameResult.AIWin)
            {
                return WinScore;
            }

            if (terminal == GameResult.HumanWin)
            {
                return -WinScore;
            }

            if (terminal == GameResult.Draw)
            {
                return 0;
            }

            int score = 0;

            // 1. Center column control
            int centerCol = GameState.Columns / 2; // Column 3
            for (int row = 0; row < GameState.Rows; row++)
            {
                Player centerCell = state.GetCell(centerCol, row);
                if (centerCell == Player.AI)
                {
                    score += 4;
                }
                else if (centerCell == Player.Human)
                {
                    score -= 4;
                }

                Player leftCenter = state.GetCell(centerCol - 1, row);
                if (leftCenter == Player.AI) score += 2;
                else if (leftCenter == Player.Human) score -= 2;

                Player rightCenter = state.GetCell(centerCol + 1, row);
                if (rightCenter == Player.AI) score += 2;
                else if (rightCenter == Player.Human) score -= 2;
            }

            // 2. Evaluate all 69 4-cell windows across the board
            // Horizontal windows
            for (int row = 0; row < GameState.Rows; row++)
            {
                for (int col = 0; col <= GameState.Columns - 4; col++)
                {
                    score += EvaluateWindow(state, col, row, 1, 0);
                }
            }

            // Vertical windows
            for (int col = 0; col < GameState.Columns; col++)
            {
                for (int row = 0; row <= GameState.Rows - 4; row++)
                {
                    score += EvaluateWindow(state, col, row, 0, 1);
                }
            }

            // Ascending diagonal (/)
            for (int col = 0; col <= GameState.Columns - 4; col++)
            {
                for (int row = 0; row <= GameState.Rows - 4; row++)
                {
                    score += EvaluateWindow(state, col, row, 1, 1);
                }
            }

            // Descending diagonal (\)
            for (int col = 0; col <= GameState.Columns - 4; col++)
            {
                for (int row = 3; row < GameState.Rows; row++)
                {
                    score += EvaluateWindow(state, col, row, 1, -1);
                }
            }

            return score;
        }

        private static int EvaluateWindow(GameState state, int startCol, int startRow, int dCol, int dRow)
        {
            int aiCount = 0;
            int humanCount = 0;

            for (int i = 0; i < 4; i++)
            {
                Player cell = state.GetCell(startCol + i * dCol, startRow + i * dRow);
                if (cell == Player.AI)
                {
                    aiCount++;
                }
                else if (cell == Player.Human)
                {
                    humanCount++;
                }
            }

            // Contested window cannot produce a 4-in-a-row for either side.
            if (aiCount > 0 && humanCount > 0)
            {
                return 0;
            }

            if (aiCount == 4) return WinScore;
            if (aiCount == 3) return 50;
            if (aiCount == 2) return 10;
            if (aiCount == 1) return 1;

            // Slightly stronger negative weights encourage proactive blocking.
            if (humanCount == 4) return -WinScore;
            if (humanCount == 3) return -65;
            if (humanCount == 2) return -12;
            if (humanCount == 1) return -1;

            return 0;
        }
    }
}
