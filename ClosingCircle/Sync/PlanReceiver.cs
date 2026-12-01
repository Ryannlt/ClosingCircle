using ClosingCircle.Domain;
using ClosingCircle.Visual.Menu;
using UnityEngine;

// A push can only arrive after config has been applied, so last write wins is the whole precedence rule.

namespace ClosingCircle.Sync
{
    public static class PlanReceiver
    {
        private static readonly PlanReassembler Reassembler = new PlanReassembler();

        private static string _appliedPayload;
        private static int _appliedRevision = -1;

        public static void Reset()
        {
            Reassembler.Reset();
            _appliedPayload = null;
            _appliedRevision = -1;
        }

        // Returns true if the message was ours, so the caller knows to stop treating it as chat.
        public static bool OnMessage(string text)
        {
            if (!Reassembler.Accept(text, out string payload)) return false;

            // The server repeats the plan while clients load, and reapplying it would rebuild the wall and an open panel for nothing.
            // Anything that changed the zone locally since the last push bumps the revision, and then the push applies again.
            if (payload != _appliedPayload || ZoneService.Revision != _appliedRevision) ApplyPayload(payload);

            return true;
        }

        private static void ApplyPayload(string payload)
        {
            if (!PlanCodec.TryDecode(payload, out ZoneState state))
            {
                Logger.Log("Received a zone push that could not be read. Keeping the current zone.",
                           LogLevel.WARNING);
                return;
            }

            Apply(state);
            _appliedPayload = payload;
            _appliedRevision = ZoneService.Revision;
            Logger.Log($"Applied a pushed zone: {ZoneService.Describe()}", LogLevel.DEBUG);

            // An open panel is showing these values, so it has to follow them.
            // Staged edits survive the rebuild, which is the point of holding them outside the widgets.
            if (ZonePanel.IsOpen) ZonePanel.Refresh();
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

            // Only shown in the admin panel on a client, but without these it showed this client's config and flipped a toggle straight back after the server had taken the change.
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

            // And the revision, which is what an open preview watches to know it has gone stale.
            // Safe on a client: only the server broadcasts, so this cannot echo back out.
            ZoneService.MarkChanged();
        }
    }
}
