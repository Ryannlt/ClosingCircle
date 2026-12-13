using System.Collections.Generic;
using ClosingCircle.Shared.Access;
using ClosingCircle.Shared.Logging;
using ClosingCircle.Shared.Panel.Protocol;
using ClosingCircle.Shared.Storage;
using ClosingCircle.Systems;
using Holdfast.Modding;

namespace ClosingCircle.Features.XuiTab
{
    // Who may use which part of the tab: admins everything, everyone what the Everyone config line opens, and groups what XUI grants them as circle.<part>.
    // XUI's groups are read from its cfgs after load and whenever its Panel.AccessVersion changes; a server isn't known to hear another mod's store writes, so that version is polled.
    public sealed class CircleAccess
    {
        private const float PollSeconds = 2f;

        private readonly IModNetworking _networking;
        private readonly ModLog _log;
        private readonly ISettingsStore _store;
        private readonly AccessRules _rules = new AccessRules();
        private readonly Rendezvous _rendezvous = new Rendezvous();
        private readonly Dictionary<int, string> _backendIds = new();
        private readonly HashSet<int> _superadmins = new();
        private string _version;
        private float _nextPoll;

        public CircleAccess(IModNetworking networking, ModLog log)
        {
            _networking = networking;
            _log = log.For("Access");
            _store = new FallbackStore(() => ServerFilesSeam.Current is IServerFiles files ? new CfgStore(files, _log) : null, new PrefsStore(), _log);
        }

        public void OnJoined(int playerId, string backendId, bool isSuperadmin)
        {
            _backendIds[playerId] = backendId ?? string.Empty;
            if (isSuperadmin) _superadmins.Add(playerId);
            else _superadmins.Remove(playerId);
        }

        public void OnLeft(int playerId)
        {
            _backendIds.Remove(playerId);
            _superadmins.Remove(playerId);
        }

        public bool MayUse(int playerId, string part)
        {
            bool admin = IsAdmin(playerId);
            if (admin || Contains(TabParts.Everyone, part)) return true;

            var subject = new AccessSubject(false, _backendIds.TryGetValue(playerId, out string id) ? id : string.Empty);
            return _rules.MayRun(subject, TabParts.GrantPrefix + part);
        }

        // What AdminAccess on the player's PC needs to know.
        public string RightsOf(int playerId)
        {
            var rights = new List<string>();
            if (IsAdmin(playerId)) rights.Add(AdminAccess.AdminRight);
            if (MayUse(playerId, TabParts.Caster)) rights.Add(AdminAccess.CasterRight);
            return string.Join(",", rights);
        }

        public void Tick(float now)
        {
            if (now < _nextPoll) return;

            _nextPoll = now + PollSeconds;
            string version = VersionOfXui();
            if (_version == version) return;

            _version = version;
            AccessFiles.ReadAll(_store, OnRead);
        }

        private bool IsAdmin(int playerId) => _superadmins.Contains(playerId) || AdminRegistry.IsAdmin(playerId);

        // Empty until XUI has written one, which still reads the files once, since XUI may have kept them from an earlier run.
        private string VersionOfXui()
        {
            if (!_rendezvous.TryFindHost(out uint host) || !_networking.SessionDataStore.TryGetValue(host, PanelWire.AccessVersionKey, out byte[] value)) return string.Empty;

            return PanelWire.Text(value);
        }

        private void OnRead(Dictionary<string, string> texts)
        {
            if (texts.Count == 0)
            {
                _log.Debug("XUI has written no groups, so only admins and what Everyone opens count.");
                return;
            }

            var problems = new List<string>();
            _rules.Book = AccessText.Read(AccessFiles.Joined(texts), problems);
            problems.ForEach(_log.Warning);
            _log.Info($"XUI's groups read: {_rules.Book.Groups.Count} groups, {_rules.Book.MemberCount} members.");
        }

        private static bool Contains(IReadOnlyCollection<string> parts, string part)
        {
            foreach (string open in parts)
            {
                if (open == part) return true;
            }
            return false;
        }
    }
}
