using System;
using UnityEngine;

namespace ClosingCircle.Shared.Storage
{
    // The key prefix is XUI's on purpose: ClosingCircle reads the groups XUI keeps.
    // Server PlayerPrefs survive a restart and are shared by every mod in the process, so a module reads the same text.
    public sealed class PrefsStore : ISettingsStore
    {
        private const string KeyPrefix = "XUI.";

        // PlayerPrefs needs nothing made first.
        public void Prepare(Action done) => done();

        public void Read(string name, Action<string> done) => done(PlayerPrefs.HasKey(KeyPrefix + name) ? PlayerPrefs.GetString(KeyPrefix + name) : null);

        public bool IsUnreadable(string name) => false;

        public bool Write(string name, string text)
        {
            PlayerPrefs.SetString(KeyPrefix + name, text);
            PlayerPrefs.Save();
            return true;
        }
    }
}
