using System.Collections.Generic;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Low-poly curved banana: a pentagonal tube bent along an arc in the XY plane (length along X),
    /// flat shaded. Submesh 0 = peel, submesh 1 = stem and tip caps.
    /// Triangles = 10 * segments + 10 (LOD0 12 seg = 130, LOD1 6 seg = 70).
    /// </summary>
    public static class ProceduralBananaMesh
    {
        public const int Lod0Segments = 12;
        public const int Lod1Segments = 6;

        private const int Sides = 5;
        private const float Length = 0.21f;
        private const float Bend = 0.035f;
        private const float MaxRadius = 0.021f;
        private const float StemLength = 0.018f;
        private const float TipLength = 0.006f;

        public static Mesh Build(int segments)
        {
            segments = Mathf.Max(2, segments);
            var rings = new Vector3[segments + 1, Sides];
            var centers = new Vector3[segments + 1];
            var tangents = new Vector3[segments + 1];

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 c = new Vector3((t - 0.5f) * Length, Bend * 4f * t * (1f - t), 0f);
                Vector3 tan = new Vector3(Length, Bend * 4f * (1f - 2f * t), 0f).normalized;
                Vector3 n = new Vector3(-tan.y, tan.x, 0f);
                float r = MaxRadius * (0.3f + 0.7f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)), 0.7f));
                centers[i] = c;
                tangents[i] = tan;
                for (int k = 0; k < Sides; k++)
                {
                    float a = 2f * Mathf.PI * k / Sides;
                    rings[i, k] = c + r * (Mathf.Cos(a) * n + Mathf.Sin(a) * Vector3.forward);
                }
            }

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var body = new List<int>();
            var caps = new List<int>();

            for (int i = 0; i < segments; i++)
            {
                Vector3 axis = (centers[i] + centers[i + 1]) * 0.5f;
                for (int k = 0; k < Sides; k++)
                {
                    int k1 = (k + 1) % Sides;
                    AddTri(verts, normals, body, rings[i, k], rings[i, k1], rings[i + 1, k1], axis);
                    AddTri(verts, normals, body, rings[i, k], rings[i + 1, k1], rings[i + 1, k], axis);
                }
            }

            Vector3 stem = centers[0] - tangents[0] * StemLength;
            Vector3 tip = centers[segments] + tangents[segments] * TipLength;
            for (int k = 0; k < Sides; k++)
            {
                int k1 = (k + 1) % Sides;
                AddTri(verts, normals, caps, stem, rings[0, k1], rings[0, k], centers[0] + tangents[0]);
                AddTri(verts, normals, caps, tip, rings[segments, k], rings[segments, k1], centers[segments] - tangents[segments]);
            }

            var mesh = new Mesh { name = "SM_Banana_" + segments + "seg" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(body, 0);
            mesh.SetTriangles(caps, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Adds a flat-shaded triangle facing away from <paramref name="inside"/>.</summary>
        private static void AddTri(List<Vector3> verts, List<Vector3> normals, List<int> tris,
            Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f)
            {
                (b, c) = (c, b);
                n = -n;
            }
            int start = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
        }
    }
}
