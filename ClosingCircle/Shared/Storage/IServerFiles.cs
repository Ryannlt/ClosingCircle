using System;

namespace ClosingCircle.Shared.Storage
{
    // Files on the server box, which only the [ServerOnly] part of the mod can reach.
    public interface IServerFiles
    {
        // The dedicated server's own folder, with forward slashes and no slash at the end.
        string Folder { get; }

        // done gets null when the file is missing or unreadable.
        void Read(string path, Action<string> done);

        // After a read gave null: the file is there but wouldn't open, as one another program holds, so writing it would lose what is in it.
        bool IsUnreadable(string path);

        bool Write(string path, string text, out string error);

        // Makes the folder if it is missing; done gets an empty text once the folder takes files, else what went wrong.
        void MakeFolder(string folder, Action<string> done);

        // done gets an empty text once the file is gone, else what went wrong.
        void Delete(string path, Action<string> done);
    }

    // Common code can't name a [ServerOnly] type, so the server part fills this in from its own OnModLoaded, as the HBox docs prescribe.
    // It is the one static the mod keeps, and the server part clears it on unload.
    public static class ServerFilesSeam
    {
        public static IServerFiles Current { get; set; }
    }
}
