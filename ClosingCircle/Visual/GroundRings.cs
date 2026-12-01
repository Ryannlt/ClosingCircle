using ClosingCircle.Domain;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Draws ground rings through materials of its own, so two sets can fade on their own clocks.
// Sprites/Default is one of Unity's always-included shaders, blends by vertex alpha and draws both faces, so no shader of ours is needed.

namespace ClosingCircle.Visual
{
    public sealed class GroundRings
    {
        private const string ShaderName = "Sprites/Default";

        // Past this a mesh needs 32-bit indices.
        private const int MaxShortIndexVertices = 65535;

        private const int LineSubmesh = 0;
        private const int FillSubmesh = 1;
        private const int Submeshes = 2;

        private static bool _warnedNoShader;

        private readonly List<Mesh> _meshes = new List<Mesh>();
        private Material _line;
        private Material _fill;

        public bool IsEmpty => _meshes.Count == 0;

        public void Add(GroundRingMesh ring)
        {
            var mesh = new Mesh
            {
                indexFormat = ring.Vertices.Count > MaxShortIndexVertices ? IndexFormat.UInt32 : IndexFormat.UInt16
            };

            mesh.SetVertices(ring.Vertices);
            mesh.SetColors(ring.Colors);
            mesh.subMeshCount = Submeshes;
            mesh.SetTriangles(ring.LineTriangles, LineSubmesh);
            mesh.SetTriangles(ring.FillTriangles, FillSubmesh);
            mesh.RecalculateBounds();
            _meshes.Add(mesh);
        }

        // Fill is how strongly the tint starts beside the line, from 0 to 1.
        public void Draw(Color color, float alpha, float fill)
        {
            if (IsEmpty || alpha <= 0f || !TryGetMaterials()) return;

            _line.color = new Color(color.r, color.g, color.b, alpha);
            _fill.color = new Color(color.r, color.g, color.b, alpha * Mathf.Clamp01(fill));

            for (int i = 0; i < _meshes.Count; i++)
            {
                Graphics.DrawMesh(_meshes[i], Matrix4x4.identity, _line, 0, null, LineSubmesh);
                Graphics.DrawMesh(_meshes[i], Matrix4x4.identity, _fill, 0, null, FillSubmesh);
            }
        }

        // Meshes made in code are not freed with anything else, so they are destroyed here.
        public void Clear()
        {
            for (int i = 0; i < _meshes.Count; i++)
                if (_meshes[i] != null) Object.Destroy(_meshes[i]);

            _meshes.Clear();
        }

        public void Dispose()
        {
            Clear();
            if (_line != null) Object.Destroy(_line);
            if (_fill != null) Object.Destroy(_fill);
            _line = null;
            _fill = null;
        }

        private bool TryGetMaterials()
        {
            if (_line != null) return true;

            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                WarnNoShader();
                return false;
            }

            _line = new Material(shader) { name = "ClosingCircle_GroundLine" };
            _fill = new Material(shader) { name = "ClosingCircle_GroundFill" };
            return true;
        }

        private static void WarnNoShader()
        {
            if (_warnedNoShader) return;

            _warnedNoShader = true;
            Logger.Log($"{ShaderName} is not loaded, so ground rings are not drawn.", LogLevel.ERROR);
        }
    }
}
