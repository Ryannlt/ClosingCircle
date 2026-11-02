using ClosingCircle.Core;
using ClosingCircle.Domain;
using System.Collections.Generic;
using UnityEngine;

// Server side. Keeps the authoritative zone in the synced session store whenever it changes, so an rc edit
// mid-round does not leave everyone drawing yesterday's plan.
//
// The store also hands the whole of it to anyone who connects later. That matters more than it looks: without the
// plan a late client falls back on what its own config built, where no stage is resolved and every center reads
// as its placeholder, so they watch the zone close on the wrong place entirely.

namespace ClosingCircle.Sync
{
    public static class PlanBroadcaster
    {
        private static int _sentRevision = -1;

        public static void Reset() => _sentRevision = -1;

        // Called from the round clock. Cheap: an int compare on every frame, work only when something moved.
        public static void Step()
        {
            if (_sentRevision == ZoneService.Revision) return;

            _sentRevision = ZoneService.Revision;
            PushToAll();
        }

        public static void PushToAll()
        {
            if (GameFacade.PublishPlan(PlanCodec.Encode(Capture())))
                Logger.Log($"Published zone revision {ZoneService.Revision}.", LogLevel.DEBUG);
        }

        public static ZoneState Capture()
        {
            var stages = new List<Stage>(ZoneService.Plan.Count);
            for (int i = 0; i < ZoneService.Plan.Count; i++) stages.Add(ZoneService.Plan.Stages[i]);

            return new ZoneState
            {
                Enabled = ZoneService.Enabled,
                Solid = ZoneService.Solid,
                ForceDisplay = ZoneService.ForceDisplay,
                Hud = ZoneService.Hud,
                Sides = ZoneService.Shape.Sides,
                Rotation = ZoneService.Shape.Rotation,
                StartRadius = ZoneService.Plan.StartRadius,
                StartCenter = ZoneService.Plan.StartCenter,
                Stages = stages,
                ColorR = Mathf.RoundToInt(ZoneService.Color.r * 255f),
                ColorG = Mathf.RoundToInt(ZoneService.Color.g * 255f),
                ColorB = Mathf.RoundToInt(ZoneService.Color.b * 255f),
                OpacityPercent = ZoneService.Opacity * 100f,
                Height = ZoneService.Height,
                Fade = ZoneService.Fade,
                Blur = ZoneService.Blur,
                Announce = ZoneService.Announce,
                Damage = ZoneService.Damage,
                Spread = ZoneService.Spread,
                HasBisector = ZoneService.HasBisector,
                BisectorPoint = ZoneService.BisectorPoint,
                BisectorHeading = ZoneService.BisectorHeading
            };
        }
    }
}
