using UnityEngine;

// Ground height probes, carried over from MDS apart from the namespace and the terrain-only split.

namespace ClosingCircle.Core
{
    public static class TerrainSampler
    {
        // The probe ray starts this far above the highest terrain sample and travels this far down, so the
        // search window spans 20m above to 20m below that sample.
        private const float RayHeightAboveTerrain = 20f;
        private const float RayLength = 40f;

        // Surfaces the ground probe may land on. Deliberately excludes players and props.
        private static readonly string[] GroundLayerNames = { "Terrain", "Static Environment", "WalkablePlatform" };
        private static readonly int GroundMask = LayerMask.GetMask(GroundLayerNames);

        // Finds the ground height at a world X,Z, including walkable objects such as bridges and rocks.
        public static float GetYAt(Vector2 position)
        {
            float terrainY = GetTerrainYAt(position);

            Vector3 origin = new Vector3(position.x, terrainY + RayHeightAboveTerrain, position.y);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hitInfo, RayLength, GroundMask))
                return hitInfo.point.y;

            return terrainY;
        }

        // The terrain alone, so paint on the ground runs under trees and rocks rather than over them.
        // The tile holding the point wins, because SampleHeight outside a tile clamps to its edge; with no such tile the highest reading is kept.
        public static float GetTerrainYAt(Vector2 position)
        {
            Terrain[] terrains = Terrain.activeTerrains;
            if (terrains == null) return 0f;

            var world = new Vector3(position.x, 0f, position.y);
            float highest = float.MinValue;

            foreach (Terrain terrain in terrains)
            {
                if (terrain == null) continue;

                float y = terrain.SampleHeight(world) + terrain.GetPosition().y;
                if (Covers(terrain, position)) return y;
                if (y > highest) highest = y;
            }

            return highest > float.MinValue ? highest : 0f;
        }

        private static bool Covers(Terrain terrain, Vector2 position)
        {
            Vector3 corner = terrain.GetPosition();
            Vector3 size = terrain.terrainData.size;
            return position.x >= corner.x && position.x <= corner.x + size.x &&
                   position.y >= corner.z && position.y <= corner.z + size.z;
        }
    }
}
