using ClosingCircle.Domain;
using UnityEngine;

namespace ClosingCircle.ConfigVariables
{
    public class SetFade : IConfigVariable
    {
        public ConfigCommandEnum CommandName => ConfigCommandEnum.Fade;

        public bool Validate(string value) =>
            Parse.Float(value, out float fade) && SettingRanges.Get("Fade").Holds(fade);

        public void Execute(string value)
        {
            Parse.Float(value, out float fade);
            ZoneService.Fade = Mathf.Clamp01(fade);
            ZoneService.MarkLookChanged();
        }
    }
}
