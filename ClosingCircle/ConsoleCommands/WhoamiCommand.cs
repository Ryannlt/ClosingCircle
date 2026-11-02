using ClosingCircle.Core;
using ClosingCircle.Sync;
using ClosingCircle.Systems;

// The rc half of the panel's admin probe. A probe request is answered from AdminRegistry, which cannot know about
// a password login from an earlier round. The game only runs rc commands for logged-in admins, so reaching here
// proves the login: the player is added and told with a message, and nothing appears in chat.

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

        public void Execute(int playerId, string[] args)
        {
            AdminRegistry.Grant(playerId);
            GameFacade.SendToPlayer(playerId, ModMessages.Granted, string.Empty);
        }
    }
}
