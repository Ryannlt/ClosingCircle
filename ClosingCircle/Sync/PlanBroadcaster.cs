using ClosingCircle.Core;
using ClosingCircle.Domain;
using System.Collections.Generic;
using UnityEngine;

// The store also hands the plan to anyone who connects later.
// Without it a late client falls back on its own config, where no center is resolved, and watches the zone close on the wrong place.

namespace ClosingCircle.Sync
{
    public static class PlanBroadcaster
    {
        private static int _sentRevision = -1;

        public static void Reset() => _sentRevision = -1;

        // Cheap enough for every frame: an int compare, with work only when something moved.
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
