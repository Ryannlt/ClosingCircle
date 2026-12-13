using System.Collections.Generic;
using ClosingCircle.Features.XuiTab;

// Which parts of the XUI tab every player gets without a group: look by default, or a list such as look,caster, or none.

namespace ClosingCircle.ConfigVariables
{
    public class SetEveryone : IConfigVariable
    {
        public ConfigCommandEnum CommandName => ConfigCommandEnum.Everyone;

        public bool Validate(string value) => TabParts.TryParse(value, out _);

        public void Execute(string value)
        {
            TabParts.TryParse(value, out List<string> parts);
            TabParts.OpenToEveryone(parts);
        }
    }
}
