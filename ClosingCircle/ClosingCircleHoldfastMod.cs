using ClosingCircle.Centers;
using ClosingCircle.ConfigVariables;
using ClosingCircle.ConsoleCommands;
using ClosingCircle.Core;
using ClosingCircle.Domain;
using ClosingCircle.Sync;
using ClosingCircle.Systems;
using ClosingCircle.Visual;
using ClosingCircle.Features.XuiTab;
using Holdfast.Modding;
using UnityEngine;

// The entry, GameFacade and the XUI tab's link are the only code that names a Holdfast type.

namespace ClosingCircle
{
    public class ClosingCircleHoldfastMod : IHoldfastMod
    {
        private const float ReportSeconds = 5f;

        private static bool _isServer;
        private static bool _isClient;
        private static bool _sawRoundTimer;
        private static bool _warnedAboutTimer;
        private static float _nextReport;

        // Server only: the Circle tab in XUI.
        private static CircleTab _tab;

        // A shipped mod guarded its damage this way, so a client that also reports itself as a server cannot start slapping people.
        private static bool ShouldEnforce => _isServer && !_isClient;

        public void OnModLoaded(ModHandles handles, ModLoadReason reason)
        {
            GameFacade.Initialize(handles.Console, handles.Networking, handles.ClientQueries);

            // The side is asked for rather than announced: a server is handed server queries, a client client ones.
            QueryLocalIdentity identity = default;
            bool known = handles.ServerQueries != null
                ? handles.ServerQueries.TryGetLocalIdentity(out identity)
                : handles.ClientQueries != null && handles.ClientQueries.TryGetLocalIdentity(out identity);

            _isServer = known && identity.IsServer;
            _isClient = known && identity.IsClient;
            if (!known) Logger.Log("The game did not say which side this is, so the circle stays off.", LogLevel.ERROR);
            else Logger.Log(_isServer ? "Running on the server." : "Not running as the server.", LogLevel.INFO);

            if (ShouldEnforce && handles.Networking != null) _tab = new CircleTab(handles.Networking);
            if (!_isClient) return;

            ClientDisplay.Load(identity.SteamId);
            CasterPreview.Load();

            // A plan already in the store arrived before this mod was listening for changes.
            string plan = GameFacade.ReadPlan();
            if (plan != null) PlanReceiver.Apply(plan);
        }

        // HBox unloads the mod at every map rotation and when leaving a server.
        // The zone's objects and the tab's link to XUI go with it.
        public void OnModUnloaded(ModUnloadReason reason)
        {
            ZoneVisual.Reset();
            ZoneWall.Reset();
            ZoneHud.Reset();
            PlanReceiver.Reset();
            AdminRegistry.Reset();
            AdminAccess.Reset();
            _tab?.Dispose();
            _tab = null;
        }

        public void PassConfigVariables(string[] value)
        {
            ConfigManager.Process(value);

            // The server's plan wins over this client's own config, whichever of the two arrived first.
            if (_isClient) PlanReceiver.Reapply();
        }

        public void OnRoundDetails(int roundId, string serverName, string mapName, FactionCountry attackingFaction,
                                   FactionCountry defendingFaction, GameplayMode gameplayMode, GameType gameType)
        {
            _sawRoundTimer = false;
            _warnedAboutTimer = false;

            PlayerRegistry.Reset();
            VehicleRegistry.Reset();
            ZoneEnforcer.Reset();
            ZoneVisual.Reset();
            ZoneWall.Reset();
            ZoneHud.Reset();
            ZonePusher.Reset();
            LocalPlayer.Reset();
            StageAnnouncer.Reset();
            CenterResolver.Reset();
            PlanAudit.Reset();
            ZoneService.ResetRoundClock();
            PlanBroadcaster.Reset();
            PlanPreview.Reset();
            NextRing.Reset();

            // After the resets, so the broadcaster publishes what it reads, and before the round line, so that line shows where the circle will really start.
            SpawnLayout.Apply();

            // The resets and the spawn layout both write over the zone, and the server's plan has to stay on top.
            if (_isClient) PlanReceiver.Reapply();

            Logger.Log($"Round {roundId} on {mapName}. {ZoneService.Describe()}", LogLevel.INFO);
        }

        // Fires every frame on both sides with the same synchronized value, so it is the only clock the mod needs.
        public void OnUpdateTimeRemaining(float time)
        {
            // Both of these run before the guards below: a change must reach clients even while the zone is switched off, and a preview must draw on a rotation that has no round timer at all.
            if (ShouldEnforce)
            {
                PlanBroadcaster.Step();
                _tab?.Tick();
            }
            if (_isClient)
            {
                ReportState();
                PlanPreview.Draw(time);
            }

            // Hiding has to happen on this path rather than behind an early return.
            // Skipping the client entirely is what left a zone switched off mid-round still drawn and still solid.
            if (!ZoneService.Enabled || time < 0f)
            {
                if (_isClient)
                {
                    ZoneVisual.Hide();
                    ZoneWall.Hide();
                    ZoneHud.Hide();
                }

                if (ZoneService.Enabled) WarnAboutTimerOnce();
                return;
            }

            _sawRoundTimer = true;

            if (ShouldEnforce)
            {
                // The round length is only knowable from the clock, so the audit waits for the first tick rather than running back when config arrived.
                ZoneService.NoteRoundClock(time);
                PlanAudit.ReportOnce();

                // Before the enforcer, so a stage that comes due this frame is enforced at its resolved center rather than at the one it is about to stop using.
                CenterResolver.Step(time);
                ZoneEnforcer.Step(time);
                ZonePusher.Step(ZoneService.Evaluate(time));
                StageAnnouncer.Step(time);
            }

            if (_isClient)
            {
                // One evaluation feeds both, so the wall can never sit where the visual is not.
                ZoneSnapshot zone = ZoneService.Evaluate(time);
                ZoneVisual.Update(zone);
                ZoneWall.Update(zone);
                ZoneHud.Update(zone, time);
                NextRing.Draw(time);
            }
        }

        // The game reports a flat -1 both when a rotation has no round timer at all and when a round has run past its end, and those are indistinguishable from here unless a real value arrived first.
        private static void WarnAboutTimerOnce()
        {
            if (_warnedAboutTimer) return;
            _warnedAboutTimer = true;

            Logger.Log(_sawRoundTimer
                    ? "The round has run past its timer, so the zone is holding where it was."
                    : "This rotation has no round timer, so the zone cannot run. Set round_time_minutes above 0.",
                LogLevel.WARNING);
        }

        public void OnPlayerSpawned(int playerId, GameObject playerObject, PlayerSpawnDetails details)
        {
            // The client follows only itself, so it can stand the wall down when it is the one outside.
            if (_isClient) LocalPlayer.OnSpawned(playerId, playerObject);

            if (!ShouldEnforce || details == null) return;

            // Bots never raise a join event, so the spawn is where the server learns who is one.
            PlayerRegistry.OnJoined(playerId, details.IsBot);
            PlayerRegistry.OnSpawned(playerId, playerObject, details.Faction);
            ZoneEnforcer.OnSpawned(playerId);
        }

        public void OnPlayerHurt(int playerId, float oldHp, float newHp, EntityHealthChangedReason reason)
        {
            if (ShouldEnforce) PlayerRegistry.OnHurt(playerId, newHp);
        }

        public void OnPlayerLeft(int playerId)
        {
            if (_isClient) LocalPlayer.OnLeft(playerId);
            if (ShouldEnforce) PlayerRegistry.OnLeft(playerId);
        }

        // Fires when a player connects and again at every rotation, with whether they are on the admin list.
        public void OnServerPlayerJoined(int playerId, PlayerPlatform platform, ulong steamId, string backendId,
                                         ServerPlayerDetails details)
        {
            if (!ShouldEnforce) return;

            bool isServerAdmin = details != null && details.IsServerAdmin;
            if (isServerAdmin) AdminRegistry.Grant(playerId);
            _tab?.OnPlayerJoined(playerId, backendId, isServerAdmin);
        }

        public void OnPlayerDisconnected(int playerId)
        {
            if (!ShouldEnforce) return;

            AdminRegistry.Revoke(playerId);
            _tab?.OnPlayerLeft(playerId);
        }

        public void OnRCLogin(int playerId, string inputPassword, bool isLoggedIn)
        {
            if (ShouldEnforce && isLoggedIn) AdminRegistry.Grant(playerId);
        }

        public void OnRCCommand(int playerId, string input, string output, bool success)
        {
            if (!ShouldEnforce) return;

            // The game only runs rc commands for logged-in admins, so reaching here is proof enough.
            // It is also how a password login from an earlier round, which the registry never saw, gets the panel back.
            AdminRegistry.Grant(playerId);
            ConsoleCommandHandler.Process(playerId, input);
        }

        public void OnClientModSyncedSessionDataChanged(uint modId, string key, byte[] value)
        {
            if (!_isClient || key != GameFacade.PlanKey || value == null) return;

            PlanReceiver.Apply(GameFacade.Text(value));
        }

        public void OnClientModMessage(uint modId, string messageName, byte[] data)
        {
            if (!_isClient) return;

            string text = GameFacade.Text(data);
            switch (messageName)
            {
                case ModMessages.Preview when PreviewSignal.TryDecode(text, out float seconds): PlanPreview.Show(seconds); break;
                case ModMessages.Look: ClientDisplay.Follow(text); break;
                case ModMessages.Caster when CasterSettings.TryDecode(text, out CasterSettings caster): CasterPreview.Apply(caster); break;
                case ModMessages.Rights: AdminAccess.Grant(text); break;
            }
        }

        // Until the server answers with this player's rights: during a map change its side can load after this one, and a report sent before that is lost.
        private static void ReportState()
        {
            if (AdminAccess.Heard || Time.unscaledTime < _nextReport) return;

            _nextReport = Time.unscaledTime + ReportSeconds;
            var state = new LookState { HasOwn = ClientDisplay.HasOverride, Look = ClientDisplay.Mine, Caster = CasterPreview.Current };
            GameFacade.SendToServer(ModMessages.State, state.Encode());
        }

        public void OnServerModMessage(int playerId, uint modId, string messageName, byte[] data) =>
            _tab?.OnServerModMessage(playerId, modId, messageName, data);

        public void OnServerModSyncedSessionDataChanged(uint modId, string key, byte[] value) => _tab?.OnStoreChanged(modId, key);

        public void OnVehicleSpawned(int vehicleId, FactionCountry vehicleFaction, PlayerClass vehicleClass,
                                     GameObject vehicleObject, int ownerPlayerId)
        {
            if (ShouldEnforce) VehicleRegistry.OnSpawned(vehicleId, vehicleObject);
        }

        public void OnVehicleHurt(int vehicleId, byte oldHp, byte newHp, EntityHealthChangedReason reason) =>
            VehicleRegistry.OnHurt(vehicleId, newHp);

        // Raised on both sides: the client gets its own player, the server gets every player.
        public void OnStartFreeflight(int playerId) => OnFreeflight(playerId, flying: true);

        public void OnStopFreeflight(int playerId) => OnFreeflight(playerId, flying: false);

        private void OnFreeflight(int playerId, bool flying)
        {
            if (_isClient) LocalPlayer.OnFreeflight(flying);
            if (ShouldEnforce) ZoneEnforcer.OnFreeflight(playerId, flying);
        }
    }
}
