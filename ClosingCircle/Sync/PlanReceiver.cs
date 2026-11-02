using ClosingCircle.Domain;
using ClosingCircle.Visual.Menu;
using UnityEngine;

// Client side. The server keeps its plan in the synced session store, and that plan simply overwrites whatever
// config produced. The store can deliver it before this client has read its own config or reset for the round, so
// the latest one is kept and laid over again after both.

namespace ClosingCircle.Sync
{
    public static class PlanReceiver
    {
        private static string _latest;

        public static void Reset() => _latest = null;

        public static void Apply(string payload)
        {
            if (!PlanCodec.TryDecode(payload, out ZoneState state))
            {
                Logger.Log("Received a zone plan that could not be read. Keeping the current zone.",
                           LogLevel.WARNING);
                return;
            }

            _latest = payload;
            Apply(state);
            Logger.Log($"Applied the server's zone: {ZoneService.Describe()}", LogLevel.DEBUG);

            // An open panel is showing these values, so it has to follow them. Staged edits survive the
            // rebuild, which is the point of holding them outside the widgets.
            if (ZonePanel.IsOpen) ZonePanel.Refresh();
        }

        // After this client's own config or the round reset, either of which would otherwise win over the server.
        public static void Reapply()
        {
            if (_latest != null && PlanCodec.TryDecode(_latest, out ZoneState state)) Apply(state);
        }

        private static void Apply(ZoneState state)
        {
            ZoneService.Enabled = state.Enabled;
            ZoneService.Solid = state.Solid;
            ZoneService.ForceDisplay = state.ForceDisplay;
            ZoneService.Hud = state.Hud;

            ZoneService.Plan.StartRadius = state.StartRadius;
            ZoneService.Plan.StartCenter = state.StartCenter;
            ZoneService.Plan.Clear();
            if (state.Stages != null)
                foreach (Stage stage in state.Stages) ZoneService.Plan.Add(stage);

            ZoneService.Color = new Color(state.ColorR / 255f, state.ColorG / 255f, state.ColorB / 255f);
            ZoneService.Opacity = Mathf.Clamp01(state.OpacityPercent / 100f);
            ZoneService.Height = state.Height;
            ZoneService.Fade = state.Fade;
            ZoneService.Blur = state.Blur;

            // Only shown in the admin panel on a client, but without these it showed this client's config and
            // flipped a toggle straight back after the server had taken the change.
            if (state.HasSettings)
            {
                ZoneService.Announce = state.Announce;
                ZoneService.Damage = state.Damage;
                ZoneService.Spread = state.Spread;
                ZoneService.HasBisector = state.HasBisector;
                ZoneService.BisectorPoint = state.BisectorPoint;
                ZoneService.BisectorHeading = state.BisectorHeading;
            }

            // Both of these bump the versions the visual watches, so the mesh and ramp rebuild on their own.
            ZoneService.SetShape(state.Sides, state.Rotation);
            ZoneService.MarkLookChanged();

            // And the revision, which is what an open preview watches to know it has gone stale. Safe on a
            // client: only the server writes the store, so this cannot echo back out.
            ZoneService.MarkChanged();
        }
    }
}
