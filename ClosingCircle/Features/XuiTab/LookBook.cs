using System;
using System.Collections.Generic;
using ClosingCircle.Domain;
using ClosingCircle.Sync;

namespace ClosingCircle.Features.XuiTab
{
    // Each player's own look and caster settings, as their PC reported them.
    // The PC keeps them; a change made in XUI is written here and sent back to that player, whose PC saves it.
    public sealed class LookBook
    {
        private readonly Action<int, string, string> _send;
        private readonly Dictionary<int, LookState> _states = new();

        // send: player, message name, text.
        public LookBook(Action<int, string, string> send)
        {
            _send = send;
        }

        public LookState Of(int playerId) => _states.TryGetValue(playerId, out LookState state) ? state : LookState.None;

        // What the player sees now: their own look, or the server's.
        public DisplaySettings LookOf(int playerId)
        {
            LookState state = Of(playerId);
            return state.HasOwn ? state.Look : ZoneService.Look;
        }

        public void Report(int playerId, LookState state) => _states[playerId] = state;

        public void Forget(int playerId) => _states.Remove(playerId);

        public void SetLook(int playerId, DisplaySettings look)
        {
            LookState state = Of(playerId);
            state.HasOwn = true;
            state.Look = DisplayCodec.Clamp(look);
            Keep(playerId, state);
        }

        public void UseServerLook(int playerId)
        {
            LookState state = Of(playerId);
            state.HasOwn = false;
            Keep(playerId, state);
        }

        public void SetCaster(int playerId, CasterSettings caster)
        {
            LookState state = Of(playerId);
            state.Caster = caster.Clamped();
            _states[playerId] = state;
            _send(playerId, ModMessages.Caster, state.Caster.Encode());
        }

        private void Keep(int playerId, LookState state)
        {
            _states[playerId] = state;
            _send(playerId, ModMessages.Look, LookState.EncodeLook(state.HasOwn, state.Look));
        }
    }
}
