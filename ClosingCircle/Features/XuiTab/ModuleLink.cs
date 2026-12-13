using System;
using System.Collections.Generic;
using ClosingCircle.ConsoleCommands;
using ClosingCircle.Shared.Logging;
using ClosingCircle.Shared.Panel.Protocol;
using Holdfast.Modding;

namespace ClosingCircle.Features.XuiTab
{
    // Joins XUI as the module "circle" and answers its players: pages on Hello, the command on Run, and the pages again whenever something they show changes.
    // The join is every module's: learn the own channel from a store echo, announce under AdminPanel.Registry, find XUI's host entry, then listen on its channel.
    public sealed class ModuleLink : IDisposable
    {
        private const float PollSeconds = 1f;

        private readonly IModNetworking _networking;
        private readonly TabPages _pages;
        private readonly TabDoor _door;
        private readonly ModLog _log;
        private readonly OwnChannel _own;
        private readonly Rendezvous _rendezvous = new();
        private readonly Dictionary<int, string> _viewers = new();
        private uint _hostId;
        private bool _announced;
        private float _nextPoll;
        private string _shown = string.Empty;

        public ModuleLink(IModNetworking networking, (TabPages Pages, TabDoor Door) tab, ModLog log)
        {
            _networking = networking;
            _pages = tab.Pages;
            _door = tab.Door;
            _log = log.For("Panel");
            _own = new OwnChannel(networking);
        }

        public void Dispose() => _rendezvous.Withdraw();

        public void OnStoreChanged(uint modId, string key)
        {
            if (_own.TryLearn(modId, key)) _log.Info($"Closing Circle's channel is {modId}.");
        }

        public void OnPlayerLeft(int playerId) => _viewers.Remove(playerId);

        // Once a second: the join until XUI is found, then whether the pages still show the zone as it is.
        public void Tick(float now)
        {
            if (now < _nextPoll) return;

            _nextPoll = now + PollSeconds;
            if (_hostId == 0)
            {
                Join();
                return;
            }
            string signature = TabPages.Signature();
            if (signature == _shown) return;

            _shown = signature;
            SendToAll();
        }

        public void OnServerModMessage(int playerId, uint modId, string name, byte[] data)
        {
            if (modId != _hostId || _hostId == 0) return;

            if (name == PanelWire.Hello)
            {
                _viewers[playerId] = PanelWire.Text(data);
                Send(playerId);
            }
            else if (name == PanelWire.Bye) _viewers.Remove(playerId);
            else if (name == PanelWire.Run) Run(playerId, data);
        }

        // After a player's rights or look change, so an open tab shows them.
        public void Refresh(int playerId)
        {
            if (_viewers.ContainsKey(playerId)) Send(playerId);
        }

        private void Join()
        {
            _own.Tick();
            if (_own.IsKnown && !_announced)
            {
                _announced = true;
                _rendezvous.Announce(Rendezvous.ModuleEntry(TabPages.Module, _own.Id));
            }
            if (!_announced || !_rendezvous.TryFindHost(out uint hostId)) return;

            _hostId = hostId;
            _networking.RegisterModMessageListener(hostId);
            _networking.SessionDataStore.SetValue(PanelWire.HostKey, PanelWire.Bytes(hostId.ToString()));
            _networking.SessionDataStore.SetValue(PanelWire.CommandsKey, PanelWire.Bytes(string.Join("\n", TabParts.All)));
            _log.Info($"Joined XUI on channel {hostId}.");
        }

        private void Run(int playerId, byte[] data)
        {
            if (!PanelWire.TryReadRun(data, out PanelRun run) || run.Module != TabPages.Module) return;

            bool ok = _door.Run(playerId, run.Command, out string reply);
            _networking.SendModMessageToPlayer(playerId, PanelWire.Reply, PanelWire.WriteReply(run.Seq, ok, reply));
            _shown = TabPages.Signature();
            SendToAll();
        }

        private void SendToAll()
        {
            foreach (int playerId in new List<int>(_viewers.Keys)) Send(playerId);
        }

        private void Send(int playerId)
        {
            foreach (PanelPage page in _pages.For(playerId, _viewers[playerId]))
            {
                foreach ((string name, byte[] data) in PanelWire.PageMessages(PanelCodec.Write(page)))
                {
                    if (_networking.SendModMessageToPlayer(playerId, name, data)) continue;

                    _log.Warning($"The {page.Page} page could not be sent to player {playerId} ({data.Length} bytes in one message).");
                    return;
                }
            }
        }
    }
}
