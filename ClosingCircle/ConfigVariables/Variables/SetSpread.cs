using ClosingCircle.Domain;
using UnityEngine;

namespace ClosingCircle.ConfigVariables
{
    public class SetSpread : IConfigVariable
    {
        public ConfigCommandEnum CommandName => ConfigCommandEnum.Spread;

        public bool Validate(string value) =>
            Parse.Float(value, out float spread) && SettingRanges.Get("Spread").Holds(spread);

        public void Execute(string value)
        {
            Parse.Float(value, out float spread);
            ZoneService.Spread = Mathf.Clamp01(spread);
        }
    }
}
