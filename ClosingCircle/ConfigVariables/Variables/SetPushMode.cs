using ClosingCircle.Domain;
using System;

namespace ClosingCircle.ConfigVariables
{
    public class SetPushMode : IConfigVariable
    {
        public ConfigCommandEnum CommandName => ConfigCommandEnum.PushMode;

        public bool Validate(string value) => TryRead(value, out _);

        public void Execute(string value)
        {
            TryRead(value, out PushMode mode);
            ZoneService.PushMode = mode;
        }

        // Read by hand rather than through Enum.TryParse, so the two names are the whole vocabulary.
        private static bool TryRead(string value, out PushMode mode)
        {
            mode = PushMode.Velocity;
            if (string.Equals(value, "Velocity", StringComparison.OrdinalIgnoreCase)) return true;
            if (!string.Equals(value, "Teleport", StringComparison.OrdinalIgnoreCase)) return false;

            mode = PushMode.Teleport;
            return true;
        }
    }
}
