using System;
using System.Collections.Generic;
using ClosingCircle.Shared.Storage;

namespace ClosingCircle.Shared.Access
{
    public static class AccessFiles
    {
        // done gets each file's text by name, a missing file left out.
        public static void ReadAll(ISettingsStore store, Action<Dictionary<string, string>> done)
        {
            var texts = new Dictionary<string, string>();
            store.Read(AccessText.GroupsFile, groups =>
                store.Read(AccessText.MembersFile, members =>
                    store.Read(AccessText.ServerFile, server =>
                    {
                        Keep(texts, AccessText.GroupsFile, groups);
                        Keep(texts, AccessText.MembersFile, members);
                        Keep(texts, AccessText.ServerFile, server);
                        done(texts);
                    })));
        }

        // Every file read, joined in the order they are written, for AccessText.Read.
        public static string Joined(Dictionary<string, string> texts)
        {
            var found = new List<string>();
            foreach (string name in AccessText.Files)
            {
                if (texts.TryGetValue(name, out string text)) found.Add(text);
            }
            return string.Join("\n", found);
        }

        private static void Keep(Dictionary<string, string> texts, string name, string text)
        {
            if (text != null) texts[name] = text;
        }
    }
}
