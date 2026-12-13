using System;
using System.Collections.Generic;
using ClosingCircle.ConsoleCommands;
using ClosingCircle.Core;
using ClosingCircle.Domain;
using ClosingCircle.Shared.Logging;
using ClosingCircle.Sync;
using Holdfast.Modding;
using UnityEngine;

namespace ClosingCircle.Features.XuiTab
{
    // The server's side of the Circle tab in XUI, built once per load: who may use what, each player's look, the pages and the link to XUI.
    public sealed class CircleTab : IDisposable
    {
        private const float RightsSeconds = 1f;

        private readonly CircleAccess _access;
        private readonly LookBook _looks = new LookBook(GameFacade.SendToPlayer);
        private readonly ModuleLink _link;
        private readonly Dictionary<int, string> _rights = new();
        private float _nextRights;

        public CircleTab(IModNetworking networking)
        {
            var log = new ModLog("ClosingCircle", new UnityLogSink());
            _access = new CircleAccess(networking, log);
            _link = new ModuleLink(networking, (new TabPages(_access, _looks), new TabDoor(_access.MayUse)), log);
            ConsoleCommandHandler.Register(new FormCommand(_looks));
            ConsoleCommandHandler.Register(new LookCommand(_looks));
            ConsoleCommandHandler.Register(new CasterCommand(_looks));
        }

        public void Dispose() => _link.Dispose();

        public void OnStoreChanged(uint modId, string key) => _link.OnStoreChanged(modId, key);

        public void OnPlayerJoined(int playerId, string backendId, bool isServerAdmin) => _access.OnJoined(playerId, backendId, isServerAdmin);

        public void OnPlayerLeft(int playerId)
        {
            _access.OnLeft(playerId);
            _link.OnPlayerLeft(playerId);
            _looks.Forget(playerId);
            _rights.Remove(playerId);
        }

        public void OnServerModMessage(int playerId, uint modId, string name, byte[] data)
        {
            if (name == ModMessages.State) OnState(playerId, GameFacade.Text(data));
            else _link.OnServerModMessage(playerId, modId, name, data);
        }

        // Every frame on the server, whether or not the round has a clock.
        public void Tick()
        {
            float now = Time.unscaledTime;
            _access.Tick(now);
            _link.Tick(now);
            if (now < _nextRights) return;

            _nextRights = now + RightsSeconds;
            foreach (int playerId in new List<int>(_rights.Keys)) UpdateRights(playerId);
        }

        // A client reports its saved look once it has loaded, which is also the first moment it can hear its rights.
        private void OnState(int playerId, string text)
        {
            if (!LookState.TryDecode(text, out LookState state)) return;

            _looks.Report(playerId, state);
            _rights[playerId] = null;
            UpdateRights(playerId);
            _link.Refresh(playerId);
        }

        // Sent again only when they change: an rc login, a group changed in XUI, or the Everyone line.
        private void UpdateRights(int playerId)
        {
            string rights = _access.RightsOf(playerId);
            if (_rights[playerId] == rights) return;

            bool first = _rights[playerId] == null;
            _rights[playerId] = rights;
            GameFacade.SendToPlayer(playerId, ModMessages.Rights, rights);
            if (!first) _link.Refresh(playerId);
        }
    }
}
