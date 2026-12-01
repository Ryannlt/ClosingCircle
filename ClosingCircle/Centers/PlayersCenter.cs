using ClosingCircle.Domain;
using ClosingCircle.Systems;
using System.Collections.Generic;
using UnityEngine;

// This averages the bodies rather than the sides, so the side with more players on the field pulls the zone toward its ground.
// That is the point of the mode: it follows the fighting, for a free-for-all or a last-man-standing round.
// Live like Team, so the resolver stops its walk here and the preview shows nothing beyond this stage.

namespace ClosingCircle.Centers
{
    public class PlayersCenter : ICenterSelector
    {
        public CenterMode Mode => CenterMode.Players;

        public bool CanResolveEarly => false;

        public Vector2 Resolve(CenterContext context)
        {
            var everyone = new List<Vector2>();

            foreach (KeyValuePair<int, PlayerRegistry.Entry> player in PlayerRegistry.All)
            {
                if (!player.Value.Alive) continue;

                Vector2 position;
                if (!PlayerRegistry.TryGetGroundPosition(player.Key, out position)) continue;

                everyone.Add(position);
            }

            if (everyone.Count == 0)
            {
                Logger.Log($"Stage {context.Index} asks for a players center but nobody is alive. Holding the " +
                           "previous center.", LogLevel.WARNING);
                return context.PreviousCenter;
            }

            Vector2 center = CenterOfMass.Centroid(everyone);

            Logger.Log($"Stage {context.Index}: closing on {everyone.Count} player(s) regardless of side, " +
                       $"at ({center.x:0.#}, {center.y:0.#}).", LogLevel.INFO);

            return center;
        }
    }
}
