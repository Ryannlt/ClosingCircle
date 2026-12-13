using System;

// This folder is copied into every module that reads XUI's groups, so a change goes into every copy.
namespace ClosingCircle.Shared.Storage
{
    // A named text kept on the server between restarts.
    public interface ISettingsStore
    {
        // Gets the store ready to write, as making its folder; done runs once it is, whatever happened.
        void Prepare(Action done);

        // done gets null when there is nothing stored under the name, or it can't be read.
        void Read(string name, Action<string> done);

        // After a read gave null: there is something under the name, so Write refuses it until a later read succeeds.
        bool IsUnreadable(string name);

        bool Write(string name, string text);
    }
}
