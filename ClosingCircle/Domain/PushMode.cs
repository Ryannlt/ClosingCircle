namespace ClosingCircle.Domain
{
    // Velocity, the default, launches the player with the game's push command, and Teleport walks them in with small steps.
    // Teleport is kept so the two can be compared live.
    public enum PushMode
    {
        Velocity,
        Teleport
    }
}
