namespace ConnectFour.Core
{
    /// <summary>
    /// Represents cell ownership and turn identity.
    /// </summary>
    public enum Player : byte
    {
        None = 0,
        Human = 1,
        AI = 2
    }

    /// <summary>
    /// Represents the outcome of a Connect Four position.
    /// </summary>
    public enum GameResult : byte
    {
        Ongoing = 0,
        HumanWin = 1,
        AIWin = 2,
        Draw = 3
    }
}
