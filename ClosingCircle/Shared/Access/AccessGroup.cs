using System;
using System.Collections.Generic;

// This folder is copied into every module that decides access with XUI's groups, so a change goes into every copy.
namespace ClosingCircle.Shared.Access
{
    public sealed class AccessGroup
    {
        public AccessGroup(string name, string parent, int immunity)
        {
            Name = name;
            Parent = parent;
            Immunity = immunity;
        }

        public string Name { get; set; }

        public string Parent { get; set; }

        public int Immunity { get; set; }

        public List<string> Grants { get; } = new();

        // By grant, as core.serverAdmin.slap: what this group may do with that command, narrower than the command allows.
        public Dictionary<string, AccessRestriction> Restrictions { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public sealed class AccessMember
    {
        public AccessMember(string backendId, string group, string name)
        {
            BackendId = backendId;
            Group = group;
            Name = name;
        }

        public string BackendId { get; }

        public string Group { get; set; }

        // The name they had when last seen, for the panel and the cfg comment only.
        public string Name { get; set; }
    }
}
