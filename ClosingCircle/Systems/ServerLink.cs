using ClosingCircle.Core;
using ClosingCircle.Sync;
using ClosingCircle.Visual.Menu;

// Client side. The panel's line to the server: every command goes as a mod request and the server's answer comes
// back in the reply, so nothing about driving the circle lands in anybody's chat. The commands themselves are the
// same lines an admin could type, minus the rc in front.

namespace ClosingCircle.Systems
{
    public static class ServerLink
    {
        private const string RcPrefix = "rc ";

        public static void Command(string line)
        {
            string body = line.StartsWith(RcPrefix) ? line.Substring(RcPrefix.Length) : line;

            bool sent = GameFacade.RequestFromServer(ModMessages.Command, body, Answered,
                                                     () => ZonePanel.Answered("The server did not answer.", false));

            if (!sent) ZonePanel.Answered("Could not reach the server.", false);
        }

        private static void Answered(string reply)
        {
            if (reply == ModMessages.Denied)
            {
                ZonePanel.Answered("The server says you are not an admin.", false);
                return;
            }

            Logger.Log($"Server: {reply}", LogLevel.DEBUG);
            ZonePanel.Answered(string.IsNullOrEmpty(reply) ? "Done." : reply, true);
        }
    }
}
