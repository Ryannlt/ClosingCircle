using System;
using System.Collections.Generic;
using System.Text;

namespace ClosingCircle.Shared.Access
{
    // XUI's cfgs are written in rc's positional style, so they can be edited by hand and kept in git.
    // Their lines are group <name> <parent> <immunity>, grant <group> <access>, restrict <group> <access> <restriction>, member <AGS id> <group> # name, and adminsfile <path>.
    // Any line reads from any of the files, so a hand edit that puts one in the wrong file still counts.
    public static class AccessText
    {
        public const string GroupsFile = "groups.cfg";
        public const string MembersFile = "members.cfg";
        public const string ServerFile = "server.cfg";
        public static readonly string[] Files = { GroupsFile, MembersFile, ServerFile };
        private const string Rewritten = "The panel and rc admin rewrite this file; a hand edit is read at map load.";
        private const char Comment = '#';
        private const string GroupUsage = "a group line is group <name> <parent> <immunity>.";
        private static readonly char[] Spaces = { ' ', '\t' };

        // Word counts and places in a line, keyword first.
        private const int GroupWords = 4;
        private const int GrantWords = 3;
        private const int MemberWords = 3;
        private const int RestrictWords = 3;
        private const int MinAdminsFileWords = 2;
        private const int NameWord = 1;
        private const int SecondWord = 2;
        private const int ImmunityWord = 3;

        // Lines it can't use are skipped and named in problems, so one bad hand edit never loses the rest.
        public static AccessBook Read(string text, List<string> problems)
        {
            var book = new AccessBook();
            var lines = new List<CfgLine>();
            foreach (string raw in (text ?? string.Empty).Split('\n'))
            {
                var line = new CfgLine(raw);
                if (line.Words.Length > 0) lines.Add(line);
            }
            ReadGroups(book, lines, problems);
            ReadRest(book, lines, problems);
            return book;
        }

        // Each file's name and text, in the order they are read back.
        public static List<(string Name, string Text)> Write(AccessBook book) => new()
        {
            (GroupsFile, WriteGroups(book)),
            (MembersFile, WriteMembers(book)),
            (ServerFile, WriteServer(book)),
        };

        private static string WriteGroups(AccessBook book)
        {
            var text = new StringBuilder("# XUI groups and what each may run. ").Append(Rewritten).Append('\n');
            foreach (AccessGroup group in book.Groups)
            {
                text.Append("\ngroup ").Append(group.Name).Append(' ').Append(group.Parent).Append(' ').Append(group.Immunity).Append('\n');
                foreach (string grant in group.Grants) text.Append("grant ").Append(group.Name).Append(' ').Append(grant).Append('\n');
                WriteRestrictions(text, group);
            }
            return text.ToString();
        }

        private static void WriteRestrictions(StringBuilder text, AccessGroup group)
        {
            foreach (KeyValuePair<string, AccessRestriction> restriction in group.Restrictions)
            {
                foreach (string part in restriction.Value.Lines()) text.Append("restrict ").Append(group.Name).Append(' ').Append(restriction.Key).Append(' ').Append(part).Append('\n');
            }
        }

        private static string WriteMembers(AccessBook book)
        {
            var text = new StringBuilder("# Who is in which XUI group, by AGS id. ").Append(Rewritten).Append("\n\n");
            foreach (AccessMember member in book.Members) text.Append("member ").Append(member.BackendId).Append(' ').Append(member.Group).Append(" # ").Append(member.Name).Append('\n');
            return text.ToString();
        }

        private static string WriteServer(AccessBook book)
        {
            var text = new StringBuilder("# XUI's settings for this server. ").Append(Rewritten).Append("\n\n");
            if (!string.IsNullOrEmpty(book.AdminsFile)) text.Append("adminsfile ").Append(book.AdminsFile).Append('\n');
            return text.ToString();
        }

        // A group may name a parent further down the file, so groups are made first and given their parents after.
        private static void ReadGroups(AccessBook book, List<CfgLine> lines, List<string> problems)
        {
            var made = new List<CfgLine>();
            foreach (CfgLine line in lines)
            {
                if (!line.Is("group")) continue;

                string[] words = line.Words;
                string error = GroupUsage;
                if (words.Length == GroupWords && int.TryParse(words[ImmunityWord], out int immunity) && book.TryCreate(words[NameWord], AccessBook.UserGroup, immunity, out error)) made.Add(line);
                else problems.Add($"Skipped '{line.Text}': {error}");
            }
            foreach (CfgLine line in made)
            {
                string[] words = line.Words;
                if (!book.TrySet(words[NameWord], words[SecondWord], int.Parse(words[ImmunityWord]), out string error)) problems.Add($"Group {words[NameWord]} inherits from user instead: {error}");
            }
        }

        private static void ReadRest(AccessBook book, List<CfgLine> lines, List<string> problems)
        {
            foreach (CfgLine line in lines)
            {
                if (line.Is("group")) continue;

                string error = ReadLine(book, line);
                if (error.Length > 0) problems.Add($"Skipped '{line.Text}': {error}");
            }
        }

        private static string ReadLine(AccessBook book, CfgLine line)
        {
            string[] words = line.Words;
            string error = "unknown line.";
            if (line.Is("grant") && words.Length == GrantWords) book.TryGrant(words[NameWord], words[SecondWord], out error);
            else if (line.Is("member") && words.Length == MemberWords) book.TrySetMember(words[NameWord], words[SecondWord], line.Note, out error);
            else if (line.Is("restrict") && words.Length > RestrictWords) book.TryRestrict(words[NameWord], words[SecondWord], words[RestrictWords..], out error);
            else if (line.Is("adminsfile") && words.Length >= MinAdminsFileWords) error = SetAdminsFile(book, line);
            return error;
        }

        private static string SetAdminsFile(AccessBook book, CfgLine line)
        {
            book.AdminsFile = line.Rest;
            return string.Empty;
        }

        private readonly struct CfgLine
        {
            public CfgLine(string raw)
            {
                int comment = raw.IndexOf(Comment);
                Text = (comment < 0 ? raw : raw.Substring(0, comment)).Trim();
                Note = comment < 0 ? string.Empty : raw.Substring(comment + 1).Trim();
                Words = Text.Split(Spaces, StringSplitOptions.RemoveEmptyEntries);
            }

            public string Text { get; }

            public string Note { get; }

            public string[] Words { get; }

            // Everything after the keyword, spaces kept, for a path.
            public string Rest => Text.Substring(Words[0].Length).Trim();

            public bool Is(string keyword) => string.Equals(Words[0], keyword, StringComparison.OrdinalIgnoreCase);
        }
    }
}
