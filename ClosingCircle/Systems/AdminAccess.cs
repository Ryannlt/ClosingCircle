using ClosingCircle.Core;
using ClosingCircle.Domain;
using ClosingCircle.Sync;
using ClosingCircle.Visual.Menu;
using UnityEngine;

// Whether this client may drive the mod. Client side: the server enforces regardless, so this only decides
// whether the panel offers the controls at all.
//
// The server keeps the list and answers a probe request with a plain yes or no. It hears about whitelisted admins
// when they join and about password logins when they happen, but a login from an earlier round is older than this
// round's list. So a no is followed by one rc whoami: the game only runs rc commands for logged-in admins, so the
// server reaching it proves the login, and it says so with a message.
//
// rc login itself can only ever succeed when server_admin_password is set, so on a whitelist-only server the
// password box is dead for everybody, and the panel has to say so when nothing answers.

namespace ClosingCircle.Systems
{
    public static class AdminAccess
    {
        // How long the rc fallback gets before the panel offers a password instead.
        private const float ReplyWindow = 3f;

        public static bool IsAdmin { get; private set; }

        private static bool _probed;
        private static bool _asking;
        private static bool _fellBack;
        private static float _fellBackAt = -1f;
        private static bool _refusalShown;

        private static float _triedAt = -1f;

        // What to tell someone whose password did not work. Held here rather than in the widget because the
        // panel rebuilds its categories on every push, which would wipe a message the control owned.
        public static string LoginProblem { get; private set; }

        // Admin rights are a session property, and the mod is loaded afresh every map change, so the flag has to
        // be re-established rather than remembered.
        public static void Reset()
        {
            IsAdmin = false;
            _probed = false;
            _asking = false;
            _fellBack = false;
            _fellBackAt = -1f;
            _refusalShown = false;
            _triedAt = -1f;
            LoginProblem = null;
        }

        public static bool Waiting => _asking || (_fellBackAt >= 0f && Time.time - _fellBackAt < ReplyWindow);

        // True once the request and the rc fallback have both come back empty, which is how the panel knows to
        // offer a password instead.
        public static bool Refused => _fellBack && !IsAdmin && !Waiting;

        // Quiet and read-only. Nothing reaches chat and nothing changes, so it is safe to send unprompted.
        public static void Probe()
        {
            _probed = true;
            _fellBack = false;
            _fellBackAt = -1f;
            _refusalShown = false;

            _asking = GameFacade.RequestFromServer(ModMessages.Probe, string.Empty, OnProbeAnswered, OnProbeTimedOut);
            if (!_asking) FallBack();
        }

        // Once per round, so a panel opened at any point already knows the answer.
        public static void ProbeOnce()
        {
            if (_probed || IsAdmin) return;

            Probe();
        }

        public static void Login(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                Report("Enter the server's admin password first.");
                return;
            }

            LoginProblem = null;
            _triedAt = Time.time;

            GameFacade.Execute(MenuCommands.Login(password), logResult: false);
        }

        public static void Step()
        {
            // The fallback's window running out is the moment the panel can offer a password, and nothing else
            // would rebuild it then.
            if (!_refusalShown && Refused)
            {
                _refusalShown = true;
                if (ZonePanel.IsOpen) ZonePanel.Refresh();
            }

            // A wrong password on a server that has one answers with a failure. A server with no password set
            // never answers at all, because RequestLogin drops out before it compares anything, so silence has to
            // be reported too or the button looks broken.
            if (_triedAt < 0f || IsAdmin) return;
            if (Time.time - _triedAt < ReplyWindow) return;

            _triedAt = -1f;
            Report("No answer. This server may not use a password, in which case only the whitelist grants " +
                   "admin and there is nothing to type here.");
        }

        // Granted and never revoked: a whitelisted admin who mistypes a password is still an admin.
        public static void OnGranted()
        {
            if (IsAdmin) return;

            IsAdmin = true;
            Logger.Log("The server confirmed this client has admin tools.", LogLevel.DEBUG);

            // Guarded above by the early return, so this only runs on the transition: an open panel is showing
            // locked tabs that are no longer locked.
            if (ZonePanel.IsOpen) ZonePanel.Refresh();

            // An admin is exempt from ForceDisplay, so their own look is due back. Nothing else bumps the
            // version on this transition, and the next change to the plan could be minutes away.
            ZoneService.MarkLookChanged();
        }

        public static void OnLogin(bool succeeded)
        {
            _triedAt = -1f;

            if (succeeded)
            {
                LoginProblem = null;
                OnGranted();
                return;
            }

            Report("That password was not accepted.");
        }

        private static void OnProbeAnswered(string reply)
        {
            _asking = false;

            if (reply == ModMessages.Admin) OnGranted();
            else FallBack();
        }

        private static void OnProbeTimedOut()
        {
            _asking = false;
            FallBack();
        }

        private static void FallBack()
        {
            if (_fellBack || IsAdmin) return;

            _fellBack = true;
            _fellBackAt = Time.time;
            GameFacade.Execute(MenuCommands.Whoami(), logResult: false);
        }

        private static void Report(string problem)
        {
            LoginProblem = problem;

            if (ZonePanel.IsOpen) ZonePanel.Refresh();
        }
    }
}
