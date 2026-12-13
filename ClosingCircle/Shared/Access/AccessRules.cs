using System;

namespace ClosingCircle.Shared.Access
{
    public readonly struct AccessSubject
    {
        public AccessSubject(bool isSuperadmin, string backendId, bool isAdmin = false)
        {
            IsSuperadmin = isSuperadmin;
            BackendId = backendId ?? string.Empty;
            IsAdmin = isAdmin && !isSuperadmin;
        }

        // On the server's admin list: everything, always, and nobody below can act on them.
        public bool IsSuperadmin { get; }

        // Logged in with rc for this session but not on the list: every command, as their own rc allows, and only a superadmin above them.
        public bool IsAdmin { get; }

        public bool HasEverything => IsSuperadmin || IsAdmin;

        public string BackendId { get; }
    }

    // Grants read <module>.<command>[.<word>], as core.serverAdmin.kick or mds.xvx, and may end in .* for all below.
    // <module>.@<Category> covers a whole catalog category, and * covers everything a group may have.
    // A caller asks only about delegable commands: no grant, * included, ever reaches the rest.
    public sealed class AccessRules
    {
        public const string Everything = "*";
        public const int SuperadminImmunity = int.MaxValue;
        public const int AdminImmunity = int.MaxValue - 1;
        private const string Below = ".*";
        private const string CategoryMark = ".@";

        private AccessBook _book = new();

        // After the groups were read or changed, so pages and modules can follow.
        public event Action Changed;

        public AccessBook Book
        {
            get => _book;
            set
            {
                _book = value;
                Changed?.Invoke();
            }
        }

        public void NotifyChanged() => Changed?.Invoke();

        public bool MayRun(AccessSubject who, string access, string category = "") =>
            who.HasEverything || GrantedBy(GroupOf(who), access, category).Length > 0;

        // Whether a module's tab has anything for this player, given the module's prefix such as "mds.".
        public bool MayRunAny(AccessSubject who, string prefix)
        {
            if (who.HasEverything) return true;

            foreach (AccessGroup group in Book.Lineage(GroupOf(who)))
            {
                if (group.Grants.Exists(grant => grant == Everything || grant.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))) return true;
            }
            return false;
        }

        // The group in the named group's lineage that grants the command, the named group itself first, or empty when none does.
        public string GrantedBy(string group, string access, string category)
        {
            foreach (AccessGroup granting in Book.Lineage(group))
            {
                if (granting.Grants.Exists(grant => Covers(grant, access, category))) return granting.Name;
            }
            return string.Empty;
        }

        // The nearest restriction on the command in the player's lineage, so a group can narrow what it inherits; null for either admin rank or none at all.
        public AccessRestriction RestrictionOf(AccessSubject who, string access)
        {
            if (who.HasEverything) return null;

            foreach (AccessGroup group in Book.Lineage(GroupOf(who)))
            {
                if (group.Restrictions.TryGetValue(access, out AccessRestriction restriction)) return restriction;
            }
            return null;
        }

        // Only someone strictly below may be acted on, so two moderators can't kick each other and nobody can touch a superadmin.
        public bool MayTarget(AccessSubject actor, AccessSubject target) => actor.IsSuperadmin || ImmunityOf(actor) > ImmunityOf(target);

        public int ImmunityOf(AccessSubject who)
        {
            if (who.IsSuperadmin) return SuperadminImmunity;
            if (who.IsAdmin) return AdminImmunity;

            AccessGroup group = Book.Find(GroupOf(who));
            return group?.Immunity ?? 0;
        }

        public string GroupOf(AccessSubject who)
        {
            if (who.IsSuperadmin) return AccessBook.SuperadminName;
            if (who.IsAdmin) return AccessBook.AdminName;

            return Book.MemberOf(who.BackendId)?.Group ?? AccessBook.UserGroup;
        }

        private static bool Covers(string grant, string access, string category)
        {
            if (grant == Everything || string.Equals(grant, access, StringComparison.OrdinalIgnoreCase)) return true;
            if (grant.EndsWith(Below, StringComparison.Ordinal)) return access.StartsWith(grant.Substring(0, grant.Length - 1), StringComparison.OrdinalIgnoreCase);

            int mark = grant.IndexOf(CategoryMark, StringComparison.Ordinal);
            if (mark < 0 || category.Length == 0) return false;

            return string.Equals(grant.Substring(mark + CategoryMark.Length), category, StringComparison.OrdinalIgnoreCase)
                && access.StartsWith(grant.Substring(0, mark + 1), StringComparison.OrdinalIgnoreCase);
        }
    }
}
