using System;
using System.Collections.Generic;

namespace ClosingCircle.Shared.Access
{
    // Superadmin is never in here: it comes from the server's admin list, so nothing written here can restrict one.
    public sealed class AccessBook
    {
        public const string UserGroup = "user";
        public const string SuperadminName = "superadmin";

        // The rank of a player logged in with rc but not on the admin list; a group can't take the name.
        public const string AdminName = "rcadmin";
        public const int MaxImmunity = 99;
        private const int MaxNameLength = 24;

        private readonly List<AccessGroup> _groups = new();
        private readonly Dictionary<string, AccessMember> _members = new(StringComparer.Ordinal);

        public IReadOnlyList<AccessGroup> Groups => _groups;

        public IEnumerable<AccessMember> Members => _members.Values;

        public int MemberCount => _members.Count;

        public string AdminsFile { get; set; } = string.Empty;

        public AccessGroup Find(string name) => _groups.Find(group => string.Equals(group.Name, name, StringComparison.OrdinalIgnoreCase));

        public AccessMember MemberOf(string backendId) =>
            !string.IsNullOrEmpty(backendId) && _members.TryGetValue(backendId, out AccessMember member) ? member : null;

        public bool IsGroup(string name) => IsUser(name) || Find(name) != null;

        public static bool IsUser(string name) => string.Equals(name, UserGroup, StringComparison.OrdinalIgnoreCase);

        // The group first, then each parent up to the last one below user.
        public List<AccessGroup> Lineage(string name)
        {
            var lineage = new List<AccessGroup>();
            for (AccessGroup group = Find(name); group != null && !lineage.Contains(group); group = Find(group.Parent)) lineage.Add(group);
            return lineage;
        }

        public bool TryCreate(string name, string parent, int immunity, out string error)
        {
            if (!IsFreeName(name, out error) || !IsParent(parent, out error) || !IsImmunity(immunity, out error)) return false;

            _groups.Add(new AccessGroup(name, CanonicalGroup(parent), immunity));
            return true;
        }

        public bool TrySet(string name, string parent, int immunity, out string error)
        {
            if (!TryFind(name, out AccessGroup group, out error) || !IsParent(parent, out error) || !IsImmunity(immunity, out error)) return false;
            if (WouldLoop(group, parent)) return Fail($"{group.Name} can't inherit from {parent}, which already inherits from it.", out error);

            group.Parent = CanonicalGroup(parent);
            group.Immunity = immunity;
            return true;
        }

        public bool TryRename(string name, string newName, out string error)
        {
            if (!TryFind(name, out AccessGroup group, out error)) return false;
            if (!string.Equals(name, newName, StringComparison.OrdinalIgnoreCase) && !IsFreeName(newName, out error)) return false;

            Retarget(group.Name, newName);
            group.Name = newName;
            return true;
        }

        // Its child groups and members move up to its parent, as nobody should lose more than this group gave.
        public bool TryDelete(string name, out string error)
        {
            if (!TryFind(name, out AccessGroup group, out error)) return false;

            Retarget(group.Name, group.Parent);
            _groups.Remove(group);
            RemoveMembersOf(UserGroup);
            return true;
        }

        public bool TryGrant(string name, string access, out string error)
        {
            if (!TryFind(name, out AccessGroup group, out error)) return false;
            if (!IsWord(access)) return Fail("A grant is one word, like core.serverAdmin.kick.", out error);
            if (group.Grants.Exists(grant => SameText(grant, access))) return Fail($"{group.Name} already has {access}.", out error);

            group.Grants.Add(access);
            return true;
        }

        public bool TryRevoke(string name, string access, out string error)
        {
            if (!TryFind(name, out AccessGroup group, out error)) return false;
            if (group.Grants.RemoveAll(grant => SameText(grant, access)) > 0) return true;

            return Fail($"{group.Name} has no grant {access}. Inherited grants are revoked on the group that gives them.", out error);
        }

        // words are what follows "restrict <group> <access>"; a restriction left with nothing in it is dropped.
        public bool TryRestrict(string name, string access, string[] words, out string error)
        {
            if (!TryFind(name, out AccessGroup group, out error)) return false;
            if (!IsWord(access)) return Fail("A grant is one word, like core.serverAdmin.slap.", out error);

            if (!group.Restrictions.TryGetValue(access, out AccessRestriction restriction)) restriction = new AccessRestriction();
            if (!restriction.TryApply(words, out error)) return false;

            if (restriction.IsEmpty) group.Restrictions.Remove(access);
            else group.Restrictions[access] = restriction;
            return true;
        }

        public bool TrySetMember(string backendId, string group, string name, out string error)
        {
            if (!IsWord(backendId)) return Fail("That player has no backend id yet.", out error);
            if (!TryFind(group, out AccessGroup found, out error)) return false;

            _members[backendId] = new AccessMember(backendId, found.Name, OneLine(name));
            return true;
        }

        public bool TryRemoveMember(string backendId, out string error)
        {
            error = string.Empty;
            return _members.Remove(backendId ?? string.Empty) || Fail($"Nobody with backend id {backendId} is in a group.", out error);
        }

        private bool TryFind(string name, out AccessGroup group, out string error)
        {
            group = Find(name);
            error = group != null ? string.Empty : IsUser(name) ? "The user group is everyone and can't be changed." : $"There is no group called {name}.";
            return group != null;
        }

        private bool IsFreeName(string name, out string error)
        {
            if (!IsWord(name) || name.Length > MaxNameLength) return Fail($"A group name is one word of at most {MaxNameLength} letters.", out error);
            if (IsUser(name) || SameText(name, SuperadminName) || SameText(name, AdminName)) return Fail($"{name} is a built-in rank.", out error);
            if (Find(name) != null) return Fail($"There is already a group called {name}.", out error);

            error = string.Empty;
            return true;
        }

        private bool IsParent(string parent, out string error)
        {
            error = IsGroup(parent) ? string.Empty : $"There is no group called {parent} to inherit from.";
            return error.Length == 0;
        }

        private static bool IsImmunity(int immunity, out string error)
        {
            error = immunity >= 0 && immunity <= MaxImmunity ? string.Empty : $"Immunity goes from 0 to {MaxImmunity}.";
            return error.Length == 0;
        }

        private bool WouldLoop(AccessGroup group, string parent) => Lineage(parent).Contains(group);

        private string CanonicalGroup(string name) => IsUser(name) ? UserGroup : Find(name).Name;

        private void Retarget(string from, string to)
        {
            foreach (AccessGroup child in _groups)
            {
                if (SameText(child.Parent, from)) child.Parent = to;
            }
            foreach (AccessMember member in _members.Values)
            {
                if (SameText(member.Group, from)) member.Group = to;
            }
        }

        private void RemoveMembersOf(string group)
        {
            var leaving = new List<string>();
            foreach (AccessMember member in _members.Values)
            {
                if (SameText(member.Group, group)) leaving.Add(member.BackendId);
            }
            foreach (string backendId in leaving) _members.Remove(backendId);
        }

        // A line break in a name would start a line of its own in the cfg, which could be a grant.
        private static string OneLine(string name) => (name ?? string.Empty).Replace('\n', ' ').Replace('\r', ' ');

        private static bool IsWord(string text) => !string.IsNullOrEmpty(text) && text.IndexOfAny(new[] { ' ', '\t', '#', '\n', '\r' }) < 0;

        private static bool SameText(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
