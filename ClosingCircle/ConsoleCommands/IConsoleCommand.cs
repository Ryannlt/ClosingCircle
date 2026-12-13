namespace ClosingCircle.ConsoleCommands
{
    public interface IConsoleCommand
    {
        string Name { get; }
        string Usage { get; }
        bool Validate(string[] args, out string error);
        // False when the command understood its arguments but could not do it, which the XUI panel shows as a refusal.
        bool Execute(int playerId, string[] args);
    }
}
