using ClosingCircle.Systems;
using UnityEngine;

namespace ClosingCircle.ConfigVariables
{
    public class SetStartCenter : IConfigVariable
    {
        public ConfigCommandEnum CommandName => ConfigCommandEnum.StartCenter;

        public bool Validate(string value) => SpawnLayout.IsArgument(value) || Parse.Vector2(value, out _);

        public void Execute(string value)
        {
            if (SpawnLayout.IsArgument(value))
            {
                ZoneService.StartFromSpawns = true;
                SpawnLayout.ApplyIfRunning();
                return;
            }

            Parse.Vector2(value, out Vector2 center);
            ZoneService.StartFromSpawns = false;
            ZoneService.Plan.StartCenter = center;
        }
    }
}
