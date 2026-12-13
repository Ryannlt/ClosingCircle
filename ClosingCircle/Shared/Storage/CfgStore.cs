using System;
using ClosingCircle.Shared.Logging;

namespace ClosingCircle.Shared.Storage
{
    // A plain-text file per name in the XUI folder beside the server, readable and editable by hand.
    // When the folder can't be made, the files sit beside the server as XUI-<name> instead, and reads look in both places.
    public sealed class CfgStore : ISettingsStore
    {
        public const string FolderName = "XUI";
        private const string FlatPrefix = "XUI-";

        private readonly IServerFiles _files;
        private readonly ModLog _log;
        private bool _inFolder = true;

        public CfgStore(IServerFiles files, ModLog log)
        {
            _files = files;
            _log = log;
        }

        private string FolderPath => $"{_files.Folder}/{FolderName}";

        public void Prepare(Action done) => _files.MakeFolder(FolderPath, error =>
        {
            _inFolder = error.Length == 0;
            if (!_inFolder) _log.Warning($"Could not make the {FolderName} folder beside the server ({error}), so its files sit beside the server as {FlatPrefix}<name>.");
            done();
        });

        public void Read(string name, Action<string> done) =>
            _files.Read(InFolder(name), text =>
            {
                if (text != null || _files.IsUnreadable(InFolder(name))) done(text);
                else _files.Read(Flat(name), done);
            });

        public bool IsUnreadable(string name) => _files.IsUnreadable(InFolder(name)) || _files.IsUnreadable(Flat(name));

        public bool Write(string name, string text) => !IsUnreadable(name) && _files.Write(_inFolder ? InFolder(name) : Flat(name), text, out _);

        private string InFolder(string name) => $"{FolderPath}/{name}";

        private string Flat(string name) => $"{_files.Folder}/{FlatPrefix}{name}";
    }
}
