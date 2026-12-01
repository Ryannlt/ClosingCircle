
namespace ClosingCircle.ConfigVariables
{
    public class SetForceDisplay : IConfigVariable
    {
        public ConfigCommandEnum CommandName => ConfigCommandEnum.ForceDisplay;

        public bool Validate(string value) => Parse.Bool(value, out _);

        public void Execute(string value)
        {
            Parse.Bool(value, out bool force);
            ZoneService.ForceDisplay = force;
            ZoneService.MarkLookChanged();
        }
    }
}
