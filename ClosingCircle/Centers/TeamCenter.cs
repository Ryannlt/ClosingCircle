using ClosingCircle.Domain;
using ClosingCircle.Systems;
using HoldfastSharedMethods;
using System.Collections.Generic;
using UnityEngine;

// Reads live world state, so the resolver stops its walk here and the preview shows nothing beyond this stage.

namespace ClosingCircle.Centers
{
    public class TeamCenter : ICenterSelector
    {
        public CenterMode Mode => CenterMode.Team;

        public bool CanResolveEarly => false;

        public Vector2 Resolve(CenterContext context)
        {
            var attackers = new List<Vector2>();
            var defenders = new List<Vector2>();

            FactionCountry first = FactionCountry.None;

            foreach (KeyValuePair<int, PlayerRegistry.Entry> player in PlayerRegistry.All)
            {
                if (!player.Value.Alive) continue;

                Vector2 position;
                if (!PlayerRegistry.TryGetGroundPosition(player.Key, out position)) continue;

                // Which faction is which does not matter, only that the two are kept apart, so the first one seen names the side rather than hard-coding an attacker and a defender.
                if (first == FactionCountry.None) first = player.Value.Faction;

                if (player.Value.Faction == first) attackers.Add(position);
                else defenders.Add(position);
            }

            Vector2 center = CenterOfMass.Midpoint(attackers, defenders, context.PreviousCenter);

            Describe(context.Index, attackers.Count, defenders.Count, center);
            return center;
        }

        // Said out loud because a center that came from a fallback rather than from the players is exactly the thing that looks like a bug three rounds later.
        private static void Describe(int index, int attackers, int defenders, Vector2 center)
        {
            if (attackers == 0 && defenders == 0)
            {
                Logger.Log($"Stage {index} asks for a player center but nobody is alive. Holding the previous " +
                           "center.", LogLevel.WARNING);
                return;
            }

            if (attackers == 0 || defenders == 0)
            {
                Logger.Log($"Stage {index}: only one side is alive, so the circle is closing on the " +
                           $"{attackers + defenders} survivor(s) rather than between two teams.",
                           LogLevel.INFO);
                return;
            }

            Logger.Log($"Stage {index}: closing between {attackers} and {defenders} players, " +
                       $"at ({center.x:0.#}, {center.y:0.#}).", LogLevel.INFO);
        }
    }
}
