using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// This file is copied into every module (shared code is copied), so a change goes into every copy and the protocol version.
namespace ClosingCircle.Shared.Panel.Protocol
{
    // What one player may do, as XUI posts it under the rendezvous root: "rights <player id> <rank> <immunity> <grants joined by commas>".
    // The entries are in the server's own scene, so the modules' servers read them and no client ever does.
    // A player without an entry has no rank, and a module refuses them everything but its Everyone commands.
    public sealed class PlayerRights
    {
        public const string Role = "rights ";
        private const string SuperadminRank = "superadmin";
        private const string AdminRank = "admin";
        private const string GroupRank = "group";
        private const string Everything = "*";
        private const string Below = ".*";
        private const char Comma = ',';
        private const int RankWord = 2;
        private const int ImmunityWord = 3;
        private const int GrantsWord = 4;

        public bool IsSuperadmin { get; set; }

        // Either admin rank: on the server's admin list, or logged in with rc.
        public bool IsAdmin { get; set; }
        public int Immunity { get; set; }
        public List<string> Grants { get; set; } = new();

        // Enemy positions are for the two admin ranks, and no grant changes that.
        public bool SeesPositions => IsAdmin;

        // access is "<module key>.<command name>".
        public bool MayRun(string access, ModuleAccess level)
        {
            if (level == ModuleAccess.Everyone || IsAdmin) return true;
            return level == ModuleAccess.Granted && Grants.Exists(grant => Covers(grant, access));
        }

        // Only someone strictly below may be acted on, as in XUI's own commands.
        public bool MayTarget(PlayerRights target) => IsSuperadmin || Immunity > target.Immunity;

        public string Write(int playerId)
        {
            string rank = IsSuperadmin ? SuperadminRank : IsAdmin ? AdminRank : GroupRank;
            return $"{EntryStart(playerId)}{rank} {Immunity.ToString(CultureInfo.InvariantCulture)} {string.Join(Comma.ToString(), Grants)}";
        }

        public static string EntryStart(int playerId) => $"{Role}{playerId.ToString(CultureInfo.InvariantCulture)} ";

        // A rank this copy doesn't know comes from a newer XUI and counts as a group, so it never gives more than its grants say.
        public static PlayerRights Read(string entry)
        {
            string[] words = entry.Split(' ');
            if (words.Length <= ImmunityWord || !int.TryParse(words[ImmunityWord], NumberStyles.None, CultureInfo.InvariantCulture, out int immunity)) return new PlayerRights();

            var rights = new PlayerRights { IsSuperadmin = words[RankWord] == SuperadminRank, IsAdmin = words[RankWord] == SuperadminRank || words[RankWord] == AdminRank, Immunity = immunity };
            if (words.Length > GrantsWord) rights.Grants.AddRange(words[GrantsWord].Split(new[] { Comma }, StringSplitOptions.RemoveEmptyEntries));
            return rights;
        }

        // Server only; a client's scene has no entries, so everyone there reads as having no rank.
        public static PlayerRights OnServer(int playerId)
        {
            GameObject root = GameObject.Find(Rendezvous.RootName);
            if (root == null) return new PlayerRights();

            string start = EntryStart(playerId);
            foreach (Transform child in root.transform)
            {
                if (child.name.StartsWith(start, StringComparison.Ordinal)) return Read(child.name);
            }
            return new PlayerRights();
        }

        // XUI's AccessRules decides its own commands by the same rule, which XUI's tests hold to.
        private static bool Covers(string grant, string access)
        {
            if (grant == Everything || string.Equals(grant, access, StringComparison.OrdinalIgnoreCase)) return true;
            return grant.EndsWith(Below, StringComparison.Ordinal) && access.StartsWith(grant.Substring(0, grant.Length - 1), StringComparison.OrdinalIgnoreCase);
        }
    }
}
