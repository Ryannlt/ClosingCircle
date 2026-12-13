using System;
using ClosingCircle.Shared.Logging;

namespace ClosingCircle.Shared.Storage
{
    // The cfg route writes files without naming System.IO, which a game update may close, so PlayerPrefs takes over once a write fails.
    // After that it stays on PlayerPrefs for the session, or a later read would bring back the cfg's older text.
    public sealed class FallbackStore : ISettingsStore
    {
        private readonly Func<ISettingsStore> _makePrimary;
        private readonly ISettingsStore _fallback;
        private readonly ModLog _log;
        private ISettingsStore _primary;
        private bool _primaryFailed;

        // The primary is made at first use, since the server part that gives file access may load after this mod; null means there is none.
        public FallbackStore(Func<ISettingsStore> makePrimary, ISettingsStore fallback, ModLog log)
        {
            _makePrimary = makePrimary;
            _fallback = fallback;
            _log = log;
        }

        public void Prepare(Action done)
        {
            if (HasPrimary()) _primary.Prepare(done);
            else _fallback.Prepare(done);
        }

        public void Read(string name, Action<string> done)
        {
            if (!HasPrimary())
            {
                _fallback.Read(name, done);
                return;
            }

            _primary.Read(name, text =>
            {
                if (text != null || _primary.IsUnreadable(name)) done(text);
                else _fallback.Read(name, done);
            });
        }

        public bool IsUnreadable(string name) => HasPrimary() && _primary.IsUnreadable(name);

        public bool Write(string name, string text)
        {
            if (IsUnreadable(name)) return false;
            if (HasPrimary() && _primary.Write(name, text)) return true;

            if (!_primaryFailed) _log.Warning($"Could not write {name} beside the server, so it is kept in the server's PlayerPrefs from now on.");
            _primaryFailed = true;
            return _fallback.Write(name, text);
        }

        private bool HasPrimary()
        {
            if (_primary == null && !_primaryFailed)
            {
                _primary = _makePrimary();
                _primaryFailed = _primary == null;
            }
            return !_primaryFailed;
        }
    }
}
