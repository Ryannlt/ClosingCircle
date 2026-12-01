using ClosingCircle.Core;

// The panel's admin probe: it changes nothing, and its whole purpose is that the server answers at all, since RequestCommandExecute stays silent for non-admins.
// The reply also carries the current plan, since an admin about to open the panel is exactly who needs it.

namespace ClosingCircle.ConsoleCommands
{
    public class WhoamiCommand : IConsoleCommand
    {
        public string Name => "whoami";
        public string Usage => "whoami [quiet]";

        // The client probes at every round start, and an admin would otherwise get the reply in chat each round.
        private const string QuietArgument = "quiet";

        public bool Validate(string[] args, out string error)
        {
            error = null;
            return true;
        }

        public void Execute(int playerId, string[] args)
        {
            Sync.PlanBroadcaster.PushTo(playerId);

            bool quiet = args.Length > 0 && args[0] == QuietArgument;
            if (!quiet) GameFacade.Reply(playerId, "you have admin tools for the circle.");
        }
    }
}
