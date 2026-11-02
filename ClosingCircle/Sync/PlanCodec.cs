using ClosingCircle.Domain;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// The wire format for the zone the server keeps in the synced session store. Pure and Unity-free apart from
// Vector2, so every branch is covered by Editor tests.

namespace ClosingCircle.Sync
{
    public static class PlanCodec
    {
        public const int Version = 6;

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static string Encode(ZoneState state)
        {
            var sb = new StringBuilder();
            sb.Append(Version);
            sb.Append("|fl:").Append(state.Enabled ? 1 : 0).Append(',').Append(state.Solid ? 1 : 0)
              .Append(',').Append(state.Hud ? 1 : 0).Append(',').Append(state.ForceDisplay ? 1 : 0);
            sb.Append("|sh:").Append(state.Sides).Append(',').Append(N(state.Rotation));
            sb.Append("|st:").Append(N(state.StartRadius)).Append(',')
              .Append(N(state.StartCenter.x)).Append(',').Append(N(state.StartCenter.y));
            sb.Append("|lk:").Append(state.ColorR).Append(',').Append(state.ColorG).Append(',')
              .Append(state.ColorB).Append(',').Append(N(state.OpacityPercent)).Append(',')
              .Append(N(state.Height)).Append(',').Append(N(state.Fade)).Append(',')
              .Append(N(state.Blur));
            sb.Append("|sv:").Append(state.Announce ? 1 : 0).Append(',').Append(state.Damage).Append(',')
              .Append(N(state.Spread)).Append(',').Append(state.HasBisector ? 1 : 0).Append(',')
              .Append(N(state.BisectorPoint.x)).Append(',').Append(N(state.BisectorPoint.y)).Append(',')
              .Append(N(state.BisectorHeading));

            if (state.Stages != null)
            {
                foreach (Stage stage in state.Stages)
                {
                    sb.Append("|s:").Append(N(stage.FromTime)).Append(',').Append(N(stage.ToTime)).Append(',')
                      .Append(N(stage.Radius)).Append(',').Append(N(stage.Center.x)).Append(',')
                      .Append(N(stage.Center.y)).Append(',').Append(stage.Resolved ? 1 : 0).Append(',')
                      .Append((int)stage.Mode);
                }
            }

            return sb.ToString();
        }

        public static bool TryDecode(string payload, out ZoneState state)
        {
            state = new ZoneState { Stages = new List<Stage>() };
            if (string.IsNullOrEmpty(payload)) return false;

            string[] fields = payload.Split('|');
            if (!int.TryParse(fields[0], NumberStyles.Integer, Invariant, out int version) || version != Version)
                return false;

            for (int i = 1; i < fields.Length; i++)
            {
                string[] pair = fields[i].Split(new[] { ':' }, 2);
                if (pair.Length != 2) return false;

                string[] v = pair[1].Split(',');

                switch (pair[0])
                {
                    case "fl":
                        if (v.Length != 4) return false;
                        state.Enabled = v[0] == "1";
                        state.Solid = v[1] == "1";
                        state.Hud = v[2] == "1";
                        state.ForceDisplay = v[3] == "1";
                        break;

                    case "sh":
                        if (v.Length != 2) return false;
                        if (!int.TryParse(v[0], NumberStyles.Integer, Invariant, out state.Sides)) return false;
                        if (!F(v[1], out state.Rotation)) return false;
                        if (state.Sides < ZoneShape.MinSides) return false;
                        break;

                    case "st":
                        if (v.Length != 3) return false;
                        if (!F(v[0], out state.StartRadius)) return false;
                        if (!F(v[1], out float sx) || !F(v[2], out float sz)) return false;
                        state.StartCenter = new Vector2(sx, sz);
                        break;

                    case "lk":
                        if (v.Length != 7) return false;
                        if (!int.TryParse(v[0], NumberStyles.Integer, Invariant, out state.ColorR)) return false;
                        if (!int.TryParse(v[1], NumberStyles.Integer, Invariant, out state.ColorG)) return false;
                        if (!int.TryParse(v[2], NumberStyles.Integer, Invariant, out state.ColorB)) return false;
                        if (!F(v[3], out state.OpacityPercent)) return false;
                        if (!F(v[4], out state.Height)) return false;
                        if (!F(v[5], out state.Fade)) return false;
                        if (!F(v[6], out state.Blur)) return false;
                        break;

                    case "sv":
                        if (v.Length != 7) return false;
                        state.Announce = v[0] == "1";
                        if (!int.TryParse(v[1], NumberStyles.Integer, Invariant, out state.Damage)) return false;
                        if (!F(v[2], out state.Spread)) return false;
                        state.HasBisector = v[3] == "1";
                        if (!F(v[4], out float bx) || !F(v[5], out float bz)) return false;
                        state.BisectorPoint = new Vector2(bx, bz);
                        if (!F(v[6], out state.BisectorHeading)) return false;
                        state.HasSettings = true;
                        break;

                    case "s":
                        if (v.Length != 7) return false;
                        var stage = new Stage();
                        if (!F(v[0], out stage.FromTime)) return false;
                        if (!F(v[1], out stage.ToTime)) return false;
                        if (!F(v[2], out stage.Radius)) return false;
                        if (!F(v[3], out float cx) || !F(v[4], out float cz)) return false;
                        stage.Center = new Vector2(cx, cz);

                        // Carried so the preview can tell a decided center from one still to be rolled.
                        stage.Resolved = v[5] == "1";

                        // Nothing client side acts on the mode, but the panel names it, and without this every
                        // stage decoded as Fixed and the Stages tab misreported the whole plan.
                        if (!int.TryParse(v[6], NumberStyles.Integer, Invariant, out int mode)) return false;
                        stage.Mode = (CenterMode)mode;

                        if (!stage.IsValid) return false;
                        state.Stages.Add(stage);
                        break;

                    default:
                        // Unknown field from a newer build. Skipping keeps an old client usable rather than
                        // blanking its zone.
                        break;
                }
            }

            return state.Sides >= ZoneShape.MinSides;
        }

        private static string N(float value) => value.ToString("0.###", Invariant);

        private static bool F(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, Invariant, out value);
    }
}
