using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using Holdfast.Modding;
using UnityEngine;
using UnityEngine.Networking;

namespace ClosingCircle.Shared.Storage
{
    // System.IO is denied even here, so files are read through UnityWebRequest on file:// and written by a WebClient PUT to file://.
    [ServerOnly]
    public sealed class ServerFiles : IServerFiles
    {
        private const string Put = "PUT";
        private const string FolderNote = "readme.txt";
        private const string FolderNoteText = "XUI keeps its server data in this folder: groups, members and server settings, one cfg each. Edit them by hand while the server is down, or with the panel and rc admin while it runs.\n";
        private const string SmallPlayerFile = "app.info";
        private const string NoSuchFile = ".none";

        // How .NET starts both its messages for a file or folder that isn't there.
        private const string Missing = "Could not find";

        private readonly HashSet<string> _unreadable = new();

        public ServerFiles()
        {
            string data = Application.dataPath.Replace('\\', '/');
            DataFolder = data;
            Folder = data.Substring(0, data.LastIndexOf('/'));
        }

        public string Folder { get; }

        private string DataFolder { get; }

        public void Read(string path, Action<string> done)
        {
            Send(UnityWebRequest.Get(new Uri(path).AbsoluteUri), request => request.result == UnityWebRequest.Result.Success ? request.downloadHandler.text : ReadAgain(path), text =>
            {
                if (text != null) _unreadable.Remove(path);
                done(text);
            });
        }

        public bool IsUnreadable(string path) => _unreadable.Contains(path);

        // UnityWebRequest answers 404 for a file that is locked as for one that isn't there; WebClient's message tells them apart.
        private string ReadAgain(string path)
        {
            _unreadable.Remove(path);
            try
            {
                using var client = new WebClient();
                return Encoding.UTF8.GetString(client.DownloadData(new Uri(path))).TrimStart('\uFEFF');
            }
            catch (WebException e)
            {
                if (!e.Message.StartsWith(Missing, StringComparison.Ordinal)) _unreadable.Add(path);
                return null;
            }
        }

        public bool Write(string path, string text, out string error)
        {
            error = string.Empty;
            try
            {
                using var client = new WebClient();
                client.UploadData(new Uri(path), Put, Encoding.UTF8.GetBytes(text));
                return true;
            }
            catch (WebException e)
            {
                error = e.Message;
            }
            catch (UriFormatException e)
            {
                error = e.Message;
            }
            return false;
        }

        // A PUT can't make a folder, but a download into a file can, so a missing folder is made by downloading the player's own small app.info into it.
        public void MakeFolder(string folder, Action<string> done)
        {
            string note = $"{folder}/{FolderNote}";
            if (Write(note, FolderNoteText, out _))
            {
                done(string.Empty);
                return;
            }

            var request = new UnityWebRequest(new Uri($"{DataFolder}/{SmallPlayerFile}").AbsoluteUri, UnityWebRequest.kHttpVerbGET, new DownloadHandlerFile(note), null);
            Send(request, _ => Write(note, FolderNoteText, out string error) ? string.Empty : error, done);
        }

        // Neither System.IO nor a file:// DELETE is open to a mod, so the file is opened for a download from a file that isn't there, and the failed download removes it.
        public void Delete(string path, Action<string> done)
        {
            var target = new DownloadHandlerFile(path) { removeFileOnAbort = true };
            var request = new UnityWebRequest(new Uri(path + NoSuchFile).AbsoluteUri, UnityWebRequest.kHttpVerbGET, target, null);
            Send(request, _ => string.Empty, _ => Read(path, text => done(text == null ? string.Empty : $"{path} is still there.")));
        }

        private static void Send(UnityWebRequest request, Func<UnityWebRequest, string> result, Action<string> done)
        {
            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            operation.completed += Finished;

            void Finished(AsyncOperation _)
            {
                operation.completed -= Finished;
                string text = result(request);
                request.Dispose();
                done(text);
            }
        }
    }
}
