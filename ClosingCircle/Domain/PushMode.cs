namespace ClosingCircle.Domain
{
    // How the solid zone puts people back inside: launched with a velocity by the game's push command, or walked
    // in with small teleports. Velocity is the default; Teleport is kept so the two can be compared live.
    public enum PushMode
    {
        Velocity,
        Teleport
    }
}
