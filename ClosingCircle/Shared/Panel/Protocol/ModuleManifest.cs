using System;
using System.Collections.Generic;

// This file is copied into every module (shared code is copied), so a change goes into every copy and the protocol version.
namespace ClosingCircle.Shared.Panel.Protocol
{
    // Granted is the default: admins, and any group given the command.
    // AdminsOnly is for anything dangerous and anything that shows positions, and no grant opens it, "*" included.
    public enum ModuleAccess
    {
        Granted,
        Everyone,
        AdminsOnly,
    }

    public sealed class ManifestCommand
    {
        // The grant is "<module key>.<name>", so a name never changes once groups use it; the label may.
        public string Name { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ModuleAccess Access { get; set; }
    }

    // What a module says about itself, in its own store under PanelWire.ManifestKey.
    // Every client can read the store, so nothing private goes in here.
    public sealed class ModuleManifest
    {
        private const string EveryoneText = "everyone";
        private const string AdminsText = "admins";

        public string Title { get; set; } = string.Empty;

        // The module's own version and where to ask for help, for a server owner reading the log.
        public string Version { get; set; } = string.Empty;
        public string Support { get; set; } = string.Empty;
        public List<ManifestCommand> Commands { get; set; } = new();

        // Null when the module declares no such command.
        public ManifestCommand Find(string name) => Commands.Find(command => string.Equals(command.Name, name, StringComparison.OrdinalIgnoreCase));

        public string Write()
        {
            var json = new JsonWriter().BeginObject();
            PanelCodec.Put(json, "title", Title);
            PanelCodec.Put(json, "version", Version);
            PanelCodec.Put(json, "support", Support);
            PanelCodec.PutList(json, "commands", Commands, WriteCommand);
            return json.EndObject().ToString();
        }

        public static bool TryRead(string text, out ModuleManifest manifest)
        {
            manifest = null;
            if (!JsonReader.TryParse(text, out object tree) || !(tree is Dictionary<string, object> json)) return false;

            manifest = new ModuleManifest
            {
                Title = PanelCodec.Str(json, "title"), Version = PanelCodec.Str(json, "version"), Support = PanelCodec.Str(json, "support"),
                Commands = PanelCodec.ReadList(json, "commands", ReadCommand),
            };
            return true;
        }

        private static void WriteCommand(JsonWriter json, ManifestCommand command)
        {
            json.BeginObject().Name("name").String(command.Name);
            PanelCodec.Put(json, "label", command.Label);
            PanelCodec.Put(json, "description", command.Description);
            PanelCodec.Put(json, "access", TextOf(command.Access));
            json.EndObject();
        }

        private static ManifestCommand ReadCommand(Dictionary<string, object> json) => new()
        {
            Name = PanelCodec.Str(json, "name"), Label = PanelCodec.Str(json, "label"), Description = PanelCodec.Str(json, "description"),
            Access = AccessOf(PanelCodec.Str(json, "access")),
        };

        private static string TextOf(ModuleAccess access) =>
            access == ModuleAccess.Everyone ? EveryoneText : access == ModuleAccess.AdminsOnly ? AdminsText : string.Empty;

        // A level this XUI doesn't know comes from a newer module, so it reads as the strictest one.
        private static ModuleAccess AccessOf(string text) =>
            text.Length == 0 ? ModuleAccess.Granted : text == EveryoneText ? ModuleAccess.Everyone : ModuleAccess.AdminsOnly;
    }
}
