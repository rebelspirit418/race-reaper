using System.Collections.Generic;
using UnityEngine;

namespace RaceReaper.Vehicle
{
    /// <summary>
    /// Builds a smooth, original car body mesh by lofting rounded cross-sections along the car's length.
    /// Submesh 0 = paint (lower body and roof), submesh 1 = glass (greenhouse sides, windshield, rear window).
    /// Wheel arches are cut by lifting the body floor around each axle. No real car is copied.
    /// </summary>
    public static class CarBodyMesh
    {
        public struct Shape
        {
            public float length, halfWidth, sill, noseHeight, hoodHeight, deckHeight, tailHeight;
            public float roofHeight, windshieldBase, roofFront, roofBack, rearWindowBase, cabinHalfWidth, roofHalfWidth;
            public float frontAxle, rearAxle, archRadius;
        }

        /// <summary>Low 2000s tuner coupe.</summary>
        public static Shape Coupe => new Shape
        {
            length = 4.4f, halfWidth = 0.93f, sill = 0.26f,
            noseHeight = 0.52f, hoodHeight = 0.78f, deckHeight = 0.86f, tailHeight = 0.8f,
            roofHeight = 1.22f, windshieldBase = 0.95f, roofFront = 0.1f, roofBack = -0.55f, rearWindowBase = -1.45f,
            cabinHalfWidth = 0.78f, roofHalfWidth = 0.62f,
            frontAxle = 1.4f, rearAxle = -1.35f, archRadius = 0.44f,
        };

        /// <summary>Taller four-door sedan for traffic and police.</summary>
        public static Shape Sedan => new Shape
        {
            length = 4.5f, halfWidth = 0.92f, sill = 0.3f,
            noseHeight = 0.6f, hoodHeight = 0.86f, deckHeight = 0.92f, tailHeight = 0.88f,
            roofHeight = 1.42f, windshieldBase = 1.0f, roofFront = 0.3f, roofBack = -0.85f, rearWindowBase = -1.6f,
            cabinHalfWidth = 0.8f, roofHalfWidth = 0.68f,
            frontAxle = 1.4f, rearAxle = -1.35f, archRadius = 0.44f,
        };

        const int Stations = 48;
        const int Ring = 24;          // points around a cross-section
        const float Exponent = 4.5f;  // superellipse: higher = boxier

        public static Mesh Build(Shape s, string name)
        {
            var verts = new List<Vector3>();
            var paint = new List<int>();
            var glass = new List<int>();

            // ---------- Lower body ----------
            float half = s.length / 2f;
            int bodyStart = verts.Count;
            for (int i = 0; i <= Stations; i++)
            {
                float z = Mathf.Lerp(half, -half, i / (float)Stations);
                float top = BeltLine(s, z);
                float bottom = Floor(s, z);
                float hw = s.halfWidth * EndTaper(z / half);
                AddRing(verts, z, bottom, Mathf.Max(top, bottom + 0.05f), hw, hw, false);
            }
            Loft(bodyStart, Stations, paint, null, verts, 0f);
            Cap(verts, paint, bodyStart, true);
            Cap(verts, paint, bodyStart + Stations * Ring, false);

            // ---------- Greenhouse: upper half-sections from the belt line to the roof ----------
            int gStations = 28;
            int gStart = verts.Count;
            for (int i = 0; i <= gStations; i++)
            {
                float z = Mathf.Lerp(s.windshieldBase, s.rearWindowBase, i / (float)gStations);
                float belt = BeltLine(s, z) - 0.02f;
                float roof = RoofLine(s, z);
                float t = Mathf.InverseLerp(belt, s.roofHeight, roof);
                float bw = s.cabinHalfWidth;
                float rw = Mathf.Lerp(bw * 0.9f, s.roofHalfWidth, t);
                AddRing(verts, z, belt - (Mathf.Max(roof, belt + 0.01f) - belt), Mathf.Max(roof, belt + 0.01f), bw, rw, true);
            }
            // Faces whose normal points mostly up are roof (paint); the rest is glass.
            Loft(gStart, gStations, paint, glass, verts, 0.72f);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(paint, 0);
            mesh.SetTriangles(glass, 1);
            mesh.RecalculateNormals(50f);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        // Height of the shoulder/belt line along the car: nose -> hood -> cowl -> deck -> tail.
        static float BeltLine(Shape s, float z)
        {
            float half = s.length / 2f;
            if (z > s.windshieldBase)
            {
                float t = Mathf.InverseLerp(half, s.windshieldBase, z);
                return Mathf.Lerp(s.noseHeight, s.hoodHeight, Mathf.Sin(t * Mathf.PI * 0.5f));
            }
            if (z > s.rearWindowBase)
                return Mathf.Lerp(s.hoodHeight, s.deckHeight, Mathf.InverseLerp(s.windshieldBase, s.rearWindowBase, z));
            float r = Mathf.InverseLerp(s.rearWindowBase, -half, z);
            return Mathf.Lerp(s.deckHeight, s.tailHeight, r * r);
        }

        // Roof profile: raked windshield, flat roof, sloping rear window.
        static float RoofLine(Shape s, float z)
        {
            if (z > s.roofFront)
            {
                float t = Mathf.InverseLerp(s.windshieldBase, s.roofFront, z);
                return Mathf.Lerp(BeltLine(s, s.windshieldBase), s.roofHeight, Mathf.Sin(t * Mathf.PI * 0.5f));
            }
            if (z > s.roofBack) return s.roofHeight;
            float r = Mathf.InverseLerp(s.roofBack, s.rearWindowBase, z);
            return Mathf.Lerp(s.roofHeight, BeltLine(s, s.rearWindowBase), 1f - Mathf.Cos(r * Mathf.PI * 0.5f));
        }

        // Body floor, lifted into arches over the wheels.
        static float Floor(Shape s, float z)
        {
            float y = s.sill;
            foreach (float axle in new[] { s.frontAxle, s.rearAxle })
            {
                float d = Mathf.Abs(z - axle);
                if (d < s.archRadius)
                    y = Mathf.Max(y, 0.36f + Mathf.Sqrt(s.archRadius * s.archRadius - d * d) * 0.95f);
            }
            return y;
        }

        static float EndTaper(float u)
        {
            float a = Mathf.Abs(u);
            return 1f - 0.22f * Mathf.Pow(a, 6f);
        }

        // One superellipse ring at z. Full ring starts at the bottom and goes around; a half ring runs
        // from the right belt over the roof to the left belt. Width blends from hwMid (at yc) to hwTop.
        static void AddRing(List<Vector3> verts, float z, float bottom, float top, float hwBottom, float hwTop, bool halfRing)
        {
            float yc = (bottom + top) / 2f, hh = (top - bottom) / 2f;
            for (int k = 0; k < Ring; k++)
            {
                float a = halfRing
                    ? Mathf.Lerp(0f, Mathf.PI, k / (float)(Ring - 1))
                    : k / (float)Ring * Mathf.PI * 2f - Mathf.PI * 0.5f;
                float c = Mathf.Cos(a), sn = Mathf.Sin(a);
                float px = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / Exponent);
                float py = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 2f / Exponent);
                float hw = halfRing ? Mathf.Lerp(hwBottom, hwTop, py) : Mathf.Lerp(hwBottom, hwTop, (py + 1f) / 2f);
                verts.Add(new Vector3(px * hw, yc + py * hh, z));
            }
        }

        static void Loft(int start, int stations, List<int> primary, List<int> secondary, List<Vector3> verts, float roofDot)
        {
            bool closed = secondary == null;
            int segs = closed ? Ring : Ring - 1;
            for (int i = 0; i < stations; i++)
                for (int k = 0; k < segs; k++)
                {
                    int a = start + i * Ring + k;
                    int b = start + i * Ring + (k + 1) % Ring;
                    int c = a + Ring, d = b + Ring;
                    var list = primary;
                    if (secondary != null)
                    {
                        Vector3 n = Vector3.Cross(verts[c] - verts[a], verts[b] - verts[a]).normalized;
                        if (Mathf.Abs(n.y) < roofDot) list = secondary;
                    }
                    list.Add(a); list.Add(c); list.Add(b);
                    list.Add(b); list.Add(c); list.Add(d);
                }
        }

        static void Cap(List<Vector3> verts, List<int> tris, int ringStart, bool front)
        {
            Vector3 center = Vector3.zero;
            for (int k = 0; k < Ring; k++) center += verts[ringStart + k];
            center /= Ring;
            int ci = verts.Count;
            verts.Add(center);
            for (int k = 0; k < Ring; k++)
            {
                int a = ringStart + k, b = ringStart + (k + 1) % Ring;
                if (front) { tris.Add(ci); tris.Add(a); tris.Add(b); }
                else { tris.Add(ci); tris.Add(b); tris.Add(a); }
            }
        }
    }
}
