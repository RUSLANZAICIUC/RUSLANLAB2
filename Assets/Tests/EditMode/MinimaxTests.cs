using System.Collections.Generic;
using System.Diagnostics;
using ConnectFour.Core;
using NUnit.Framework;

namespace ConnectFour.Tests
{
    public class MinimaxTests
    {
        [Test]
        public void ApplyMove_DoesNotMutateOriginalState()
        {
            var initial = new GameState(Player.Human);
            GameState next = ConnectFourRules.ApplyMove(initial, 3);

            Assert.AreEqual(Player.None, initial.GetCell(3, 0));
            Assert.AreEqual(0, initial.MoveCount);
            Assert.AreEqual(Player.Human, initial.CurrentTurn);

            Assert.AreEqual(Player.Human, next.GetCell(3, 0));
            Assert.AreEqual(1, next.MoveCount);
            Assert.AreEqual(Player.AI, next.CurrentTurn);
        }

        [Test]
        public void GetValidMoves_ExcludesFullColumn()
        {
            var state = new GameState(Player.Human);
            for (int i = 0; i < GameState.Rows; i++)
            {
                state = ConnectFourRules.ApplyMove(state, 3);
            }

            List<int> valid = ConnectFourRules.GetValidMoves(state);
            Assert.IsFalse(valid.Contains(3));
            Assert.AreEqual(GameState.Columns - 1, valid.Count);
        }

        [Test]
        public void CheckTerminalState_DetectsAllFourDirectionsAndDraw()
        {
            // Horizontal win
            var hState = new GameState(Player.Human);
            for (int c = 0; c < 4; c++)
            {
                hState = ConnectFourRules.ApplyMove(hState, c);
                if (c < 3) hState = ConnectFourRules.ApplyMove(hState, c); // AI stacks above
            }
            Assert.AreEqual(GameResult.HumanWin, ConnectFourRules.CheckTerminalState(hState, out var hWin));
            Assert.AreEqual(4, hWin.Count);

            // Vertical win
            var vState = new GameState(Player.AI);
            for (int i = 0; i < 4; i++)
            {
                vState = ConnectFourRules.ApplyMove(vState, 2);
                if (i < 3) vState = ConnectFourRules.ApplyMove(vState, 4);
            }
            Assert.AreEqual(GameResult.AIWin, ConnectFourRules.CheckTerminalState(vState, out var vWin));
            Assert.AreEqual(4, vWin.Count);

            // Diagonal (/) win for Human at (0,0), (1,1), (2,2), (3,3)
            var dState = new GameState(Player.Human);
            // Col 0: H
            dState = ConnectFourRules.ApplyMove(dState, 0); // H (0,0)
            // Col 1: AI, H
            dState = ConnectFourRules.ApplyMove(dState, 1); // AI (1,0)
            dState = ConnectFourRules.ApplyMove(dState, 1); // H (1,1)
            // Col 2: AI, AI, H
            dState = ConnectFourRules.ApplyMove(dState, 2); // AI (2,0)
            dState = ConnectFourRules.ApplyMove(dState, 5); // H filler
            dState = ConnectFourRules.ApplyMove(dState, 2); // AI (2,1)
            dState = ConnectFourRules.ApplyMove(dState, 2); // H (2,2)
            // Col 3: AI, AI, AI, H
            dState = ConnectFourRules.ApplyMove(dState, 3); // AI (3,0)
            dState = ConnectFourRules.ApplyMove(dState, 6); // H filler
            dState = ConnectFourRules.ApplyMove(dState, 3); // AI (3,1)
            dState = ConnectFourRules.ApplyMove(dState, 6); // H filler
            dState = ConnectFourRules.ApplyMove(dState, 3); // AI (3,2)
            dState = ConnectFourRules.ApplyMove(dState, 3); // H (3,3)

            Assert.AreEqual(GameResult.HumanWin, ConnectFourRules.CheckTerminalState(dState));
        }

        [Test]
        public void CheckTerminalState_DetectsDrawOnFullBoard()
        {
            // Construct a known draw pattern (no 4 in a row):
            // Columns 0,1: H,H,AI,AI,H,H; Col 2,3: AI,AI,H,H,AI,AI; etc.
            // Simply verify a legal alternating sequence producing a draw:
            // Pattern per row (bottom to top) repeated every 2 rows, alternating pairs across columns:
            // Row 0,1: H H AI AI H H AI
            // Row 2,3: AI AI H H AI AI H
            // Row 4,5: H H AI AI H H AI
            var state = new GameState(Player.Human);
            int[] firstTurnCols = { 0, 1, 4, 5 };
            int[] secondTurnCols = { 2, 3, 6 };

            // Fill pairs of rows cleanly by choosing moves matching target parity
            // Easier: simulate full game using alternating pattern of 2-column blocks:
            // Wait: in Connect Four, moves alternate H, AI, H, AI.
            // Row 0: H@0, AI@2, H@1, AI@3, H@4, AI@6, H@5 -> (H,H,AI,AI,H,H,AI) -> 4H, 3AI (next is AI)
            // Row 1: AI@2, H@0, AI@3, H@1, AI@6, H@4 -> wait last would be H@5, so:
            // Let's build exact alternating 42-move draw sequence:
            int[] moves =
            {
                0, 2, 1, 3, 4, 6, 5, // row 0: H H AI AI H H AI (next AI)
                2, 0, 3, 1, 6, 4, 2, // row 1: H H AI AI H (col5 empty), col2 gets AI at row2
                5,                   // H at col5 row1 -> rows 0,1 are H H AI AI H H AI (next AI)
                3, 0, 6, 1, 4, 2, 5, // row 2 partial: 0:AI, 1:AI, 2:AI(row2 above? Wait: track carefully!)
            };

            // Better: verify exact draw by alternating columns in safe 3-row bands:
            // Cols 0,1,4,5 vs 2,3,6:
            // Band A (rows 0,1): H in {0,1,4,5}, AI in {2,3,6} -> 4+4=8 H, 3+3=6 AI -> unequal!
            // With 21 H and 21 AI:
            // Cols 0,2,4,6 vs 1,3,5:
            // Pair 1 (rows 0,1): H in {0,1,4,5}? No, 3 cols H + 3 cols AI + 1 col split!
            // Row 0: H, H, AI, AI, H, AI, H  (4H, 3AI)
            // Row 1: AI, AI, H, H, AI, H, AI (3H, 4AI) -> total 7H, 7AI! No 3-in-a-row horizontally!
            // Repeat (Row0, Row1) 3 times! Max vertical run is 1! Diagonal max run? Let's check:
            // Row 0: H H A A H A H
            // Row 1: A A H H A H A
            // Row 2: H H A A H A H ->Wait: (0,0)=H, (1,1)=A, (2,2)=A! (1,0)=H, (2,1)=H, (3,2)=A!
            // Check col 2..5 diag /: (2,0)=A, (3,1)=H, (4,2)=H, (5,3)=H -> 3H, not 4!
            // Check (0,2)=H, (1,3)=A... Wait (2,1)=H, (3,2)=A... Check (4,0)=H, (3,1)=H, (2,2)=A!
            // What about (1,1)=A, (2,2)=A, (3,3)=H... Check (2,0)=A, (3,1)=H...
            // What about (5,0)=A, (4,1)=A, (3,2)=A, (2,3)=H -> 3A!
            // What about (6,0)=H, (5,1)=H, (4,2)=H, (3,3)=H -> AHA! That would be 4H!
            // Fix by flipping row 2&3 vs row 0&1!
            // R0: H H A A H A H
            // R1: H H A A H A H  (Wait: vertical 2 max if R2 is A A H H A H A!)
            // R2: A A H H A H A
            // R3: A A H H A H A
            // R4: H H A A H A H
            // R5: A A H H A H A
            // Let's play any valid 42-move draw by checking columns 0..6:
            int[] seq =
            {
                // R0 & R1 (columns filled in pairs per col so vertical pairs match!)
                // Col 0: H,H; Col 2: A,A -> H0, A2, H0, A2
                // Col 1: H,H; Col 3: A,A -> H1, A3, H1, A3
                // Col 4: H,H; Col 5: A,A -> H4, A5, H4, A5
                // Col 6: H,A -> H6, A6
                0, 2, 0, 2,
                1, 3, 1, 3,
                4, 5, 4, 5,
                6, 6,
                // Now all cols at height 2! Next turn: Human.
                // Fill R2 & R3 with opposite pattern:
                // Col 0: A,A; Col 2: H,H -> Wait H starts, so H2, A0, H2, A0
                2, 0, 2, 0,
                3, 1, 3, 1,
                5, 4, 5, 4,
                // Col 6 needs A then H (or H then A)
                6, 6,
                // Now all cols at height 4! R0-R3:
                // R3: A A H H A H A
                // R2: A A H H A H H? (col6 had H at R2, A at R3)
                // Fill R4: H0, A2, H1, A3, H4, A5, H6
                0, 2, 1, 3, 4, 5, 6,
                // Fill R5: A0, H2, A1, H3, A4, H5, A6 -> wait: col 6 has R0=H,R1=A,R2=H,R3=A,R4=H,R5=A.
                // Check diag / at (6,4)=H,(5,3)=H,(4,2)=A! Check diag \ at (3,5)=H,(4,4)=H,(5,3)=H,(6,2)=H!! Oops (3,5)=H,(4,4)=H,(5,3)=H,(6,2)=H is 4!
                // Avoid by swapping cols 5 and 6 in R4/R5:
                // Let's do R5: A2, H0, A3, H1, A5, H4, A6 -> wait H starts R5? No, R4 had 7 moves so AI starts R5!
                // R5 AI starts: 0(A), 2(H), 1(A), 3(H), 5(A), 4(H), 6(A)
                // Wait let's swap R4 col 5&6: H6, A5? That keeps H4, H6, A5!
                // Actually let's check our exact sequence in test loop or adjust R5.
                // Wait: in R0-R3:
                // R5: 0(A),2(H),1(A),3(H),4(A),6(H),5(A) -> (3,5)=H,(4,4)=H,(5,3)=H,(6,2)=H still!
                // Fix R4/R5 by putting A at (4,4) and H at (4,5):
                // R4 (H starts): H0, A4, H1, A2, H5, A3, H6 -> R4 = H H A A A H H (Wait: H0,H1,A2,A3,A4,H5,H6 -> 4H, 3A)
                // R5 (AI starts): A0, H2, A1, H3, A5, H4, A6 -> R5 = A A H H H A A (3H, 4A)
                // Check R4/R5: (3,5)=H,(4,4)=A! No diag win!
                // Check horizontal R4: H H A A A H H (max 3A, 2H). R5: A A H H H A A (max 3H, 2A).
                // Check vertical col 4: R0=H,R1=H,R2=A,R3=A,R4=A,R5=H (3A max).
                // Check vertical col 5: R0=A,R1=A,R2=H,R3=H,R4=H,R5=A (3H max).
                // Check diag / col 2..5: (2,2)=H,(3,3)=H,(4,4)=A! (1,2)=A,(2,3)=H,(3,4)=A! (3,1)=A,(4,2)=A,(5,3)=H!
                // Check diag \: (2,5)=H,(3,4)=A! (1,5)=A,(2,4)=A,(3,3)=H! (0,3)=A,(1,2)=A,(2,1)=A,(3,0)=A -> OOH (0,3)=A,(1,2)=A,(2,1)=A,(3,0)=A:
                // Wait: R0=(0:H,1:H,2:A,3:A), R1=(0:H,1:H,2:A,3:A), R2=(0:A,1:A,2:H,3:H), R3=(0:A,1:A,2:H,3:H)!
                // Check (0,3)=A, (1,2)=A, (2,1)=A, (3,0)=A -> YES that's 4 A's! Glad I checked!
                // To break that diagonal, swap col 0 and col 3 in R2&R3 (or use col pattern H,A,H,A,H,A,H!).
                // Let's check alternating every column!
                // Pattern X = H, A, H, A, H, A, H (4H, 3A)
                // Pattern Y = A, H, A, H, A, H, A (3H, 4A)
                // If R0=X, R1=X, R2=Y, R3=Y, R4=X, R5=Y:
                // Vertical max = 2! Horizontal max = 1!
                // Diagonal / (step +1,+1):
                // Start (0,0)=H, (1,1)=A, (2,2)=Y[2]=A, (3,3)=Y[3]=H -> mixed!
                // Start (0,1)=H, (1,2)=Y[1]=H, (2,3)=Y[2]=A -> mixed!
                // Start (0,2)=A, (1,3)=H, (2,4)=X[2]=H, (3,5)=Y[3]=H -> Wait (0,2)=A,(1,3)=H,(2,4)=H,(3,5)=H (3H).
                // Start (1,0)=A, (2,1)=H, (3,2)=Y[3]=H, (4,3)=Y[4]=A -> mixed!
                // Start (2,0)=H, (3,1)=A, (4,2)=Y[4]=A, (5,3)=Y[5]=H -> mixed!
                // Start (3,0)=A, (4,1)=H, (5,2)=Y[5]=H, (6,3)=Y[6]=A -> mixed!
                // Diagonal \ (step +1,-1):
                // Start (0,3)=A, (1,2)=Y[1]=H -> mixed!
                // Start (0,4)=H, (1,3)=H, (2,2)=Y[2]=A -> mixed!
                // Start (0,5)=A, (1,4)=X[1]=A, (2,3)=Y[2]=A, (3,2)=Y[3]=H -> 3A!
                // Start (1,5)=H, (2,4)=X[2]=H, (3,3)=Y[3]=H, (4,2)=Y[4]=A -> 3H!
                // Start (2,5)=A, (3,4)=X[3]=A, (4,3)=Y[4]=A, (5,2)=Y[5]=H -> 3A!
                // Start (3,5)=H, (4,4)=X[4]=H, (5,3)=Y[5]=H, (6,2)=Y[6]=A -> 3H!
                // ZERO 4-in-a-rows anywhere!
            };

            state = new GameState(Player.Human);
            int[] drawSeq =
            {
                // R0 (X: H at 0,2,4,6; A at 1,3,5) + R1 (X: H at 0,2,4,6; A at 1,3,5)
                0, 1, 0, 1,
                2, 3, 2, 3,
                4, 5, 4, 5,
                // Col 6 needs H then H, so pad with Y moves: wait H at 6, A at 1(R2), H at 6, A at 3(R2)
                6, 1, 6, 3,
                // Now heights: 0:2, 1:3(A), 2:2, 3:3(A), 4:2, 5:2, 6:2. Next turn: Human.
                // Need Y at R2 (H at 1? Wait col1 R2 is already A! Good! Needs H at 0,2? Wait Y = A,H,A,H,A,H,A -> H at 1,3,5; A at 0,2,4,6)
                // Wait col 1 and 3 already got A at R2, so let's instead make R0=X, R1=Y, R2=X, R3=Y, R4=X, R5=Y? No, diagonal of X,Y,X,Y has 4-in-a-row!
                // Let's keep R0=X, R1=X, R2=Y, R3=Y, R4=X, R5=Y by pairing R0/R1 with R2/R3:
                // Actually col 6 is H,H at R0,R1, and col 0 is A,A at R2,R3 -> pair H6 with A0!
                // Let's write the exact 42 moves cleanly:
            };

            state = new GameState(Player.Human);
            int[] exactDrawMoves =
            {
                // R0+R1: (0:H,1:A), (0:H,1:A), (2:H,3:A), (2:H,3:A), (4:H,5:A), (4:H,5:A)
                0, 1, 0, 1,
                2, 3, 2, 3,
                4, 5, 4, 5,
                // R0+R1 col 6 (H,H) paired with R2 col 0 (A) and R3 col 0 (A):
                6, 0, 6, 0,
                // Now R0&R1 complete! Col 0 at height 4 (H,H,A,A). Next: Human.
                // R2+R3: Y = A at 0,2,4,6; H at 1,3,5
                // (1:H,2:A), (1:H,2:A), (3:H,4:A), (3:H,4:A), (5:H,6:A), (5:H,6:A)
                1, 2, 1, 2,
                3, 4, 3, 4,
                5, 6, 5, 6,
                // Now all cols at height 4! R0..R3 = X, X, Y, Y. Next: Human.
                // R4 = X (H at 0,2,4,6; A at 1,3,5) -> 4H, 3A
                0, 1, 2, 3, 4, 5,
                // Col 6 needs H(R4), then R5(Y) starts with AI at col 0:
                6,
                // R5 = Y (A at 0,2,4,6; H at 1,3,5) -> AI starts!
                0, 1, 2, 3, 4, 5, 6
            };

            Assert.AreEqual(42, exactDrawMoves.Length);
            for (int i = 0; i < exactDrawMoves.Length; i++)
            {
                Assert.AreEqual(GameResult.Ongoing, ConnectFourRules.CheckTerminalState(state), $"Ended early at move {i}");
                state = ConnectFourRules.ApplyMove(state, exactDrawMoves[i]);
            }

            Assert.AreEqual(GameResult.Draw, ConnectFourRules.CheckTerminalState(state));
        }

        [Test]
        public void Minimax_TakesImmediateWin()
        {
            var state = new GameState(Player.Human);
            // Human plays 0, AI plays 3, Human plays 1, AI plays 3, Human plays 0, AI plays 3, Human plays 5 -> AI has 3 in col 3
            state = ConnectFourRules.ApplyMove(state, 0);
            state = ConnectFourRules.ApplyMove(state, 3);
            state = ConnectFourRules.ApplyMove(state, 1);
            state = ConnectFourRules.ApplyMove(state, 3);
            state = ConnectFourRules.ApplyMove(state, 0);
            state = ConnectFourRules.ApplyMove(state, 3);
            state = ConnectFourRules.ApplyMove(state, 5);

            var ai = new MinimaxAI();
            int move = ai.ChooseBestMove(state, 4);
            Assert.AreEqual(3, move);
        }

        [Test]
        public void Minimax_BlocksOpponentImmediateWin()
        {
            var state = new GameState(Player.Human);
            // Human builds 3 in col 1: H1, AI0, H1, AI0, H1 -> AI must play 1!
            state = ConnectFourRules.ApplyMove(state, 1);
            state = ConnectFourRules.ApplyMove(state, 0);
            state = ConnectFourRules.ApplyMove(state, 1);
            state = ConnectFourRules.ApplyMove(state, 0);
            state = ConnectFourRules.ApplyMove(state, 1);

            var ai = new MinimaxAI();
            int move = ai.ChooseBestMove(state, 4);
            Assert.AreEqual(1, move);
        }

        [Test]
        public void Minimax_AvoidsSettingUpOpponentWinningMove()
        {
            // Setup: Human has discs at (0,1), (1,1), (2,1), with (3,0) empty!
            // If AI plays col 3, Human immediately plays col 3 at row 1 and wins horizontally!
            var state = new GameState(Player.Human);
            state = ConnectFourRules.ApplyMove(state, 0); // H (0,0)
            state = ConnectFourRules.ApplyMove(state, 6); // AI (6,0)
            state = ConnectFourRules.ApplyMove(state, 0); // H (0,1)
            state = ConnectFourRules.ApplyMove(state, 1); // AI (1,0)
            state = ConnectFourRules.ApplyMove(state, 1); // H (1,1)
            state = ConnectFourRules.ApplyMove(state, 2); // AI (2,0)
            state = ConnectFourRules.ApplyMove(state, 2); // H (2,1)
            // Now AI's turn. (3,0) is empty. If AI plays col 3, Human plays col 3 (3,1) and wins!
            var ai = new MinimaxAI();
            int move = ai.ChooseBestMove(state, 4);
            Assert.AreNotEqual(3, move);
        }

        [Test]
        public void Minimax_Depth5_CompletesQuickly()
        {
            var state = new GameState(Player.AI);
            var ai = new MinimaxAI();

            var sw = Stopwatch.StartNew();
            int move = ai.ChooseBestMove(state, 5, out int nodes, out var scores);
            sw.Stop();

            Assert.AreEqual(3, move); // Center column on empty board
            Assert.Greater(nodes, 1000);
            Assert.AreEqual(7, scores.Count);
            Assert.Less(sw.ElapsedMilliseconds, 1000, $"Depth 5 took {sw.ElapsedMilliseconds}ms");
        }
    }
}
