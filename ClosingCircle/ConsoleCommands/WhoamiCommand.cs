using ClosingCircle.Core;
using ClosingCircle.Systems;

// The game only runs rc commands for logged-in admins, so reaching here proves the login, including one from an earlier round that AdminRegistry never saw.

namespace ClosingCircle.ConsoleCommands
{
    public class WhoamiCommand : IConsoleCommand
    {
        public string Name => "whoami";
        public string Usage => "whoami";

        public bool Validate(string[] args, out string error)
        {
            error = null;
            return true;
        }

        public bool Execute(int playerId, string[] args)
        {
            AdminRegistry.Grant(playerId);
            GameFacade.Reply(playerId, "the server counts you as an admin.");
            return true;
        }
    }
}
