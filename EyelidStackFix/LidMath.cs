// Pure math of Eyelid Stack Fix: no Unity engine calls, so the same code can be tested offline on exported heads.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace EyelidStackFix
{
    /// <summary>Pairs of upper and lower eyelid points that meet when the eye closes, for both eyes.</summary>
    internal sealed class LidPairs
    {
        private const int MaxPerSide = 64;
        private readonly int[][] upper = new int[2][];
        private readonly int[][] lower = new int[2][];
        private readonly Vector3[][] axis = new Vector3[2][];   // open direction / opening: dot(delta) = part of the opening

        internal int Count(int side) { return upper[side].Length; }

        /// <summary>closedDelta = the head's own closed-eye shape. Null when no eyelids can be found.</summary>
        internal static LidPairs Find(Vector3[] v, Vector3[] closedDelta)
        {
            return Find(v, closedDelta, 0.15f, 0.35f, 0.5f) ?? Find(v, closedDelta, 0.3f, 0.5f, 0.5f) ??
                   Find(v, closedDelta, 0.3f, 0.7f, 0.35f);
        }

        private static LidPairs Find(Vector3[] v, Vector3[] d, float meet, float still, float drop)
        {
            float top = 0f;
            for (int i = 0; i < v.Length; i++) top = Math.Max(top, Len(d[i]));
            if (top < 1e-5f) return null;
            var r = new LidPairs();
            for (int side = 0; side < 2; side++)
            {
                var up = new List<int>();
                float y = 0f;
                for (int i = 0; i < v.Length; i++)
                    if (OnSide(v[i], side) && d[i].y < -drop * top) { up.Add(i); y += v[i].y; }
                if (up.Count < 3) return null;
                y /= up.Count;
                var low = new List<int>();
                for (int i = 0; i < v.Length; i++)
                    if (OnSide(v[i], side) && Len(d[i]) < still * top && Math.Abs(v[i].y - y) < 3f * top) low.Add(i);
                if (low.Count < 3) return null;

                var us = new List<int>(); var ls = new List<int>(); var ax = new List<Vector3>();
                foreach (int u in up)
                {
                    float px = v[u].x + d[u].x, py = v[u].y + d[u].y, pz = v[u].z + d[u].z;
                    float best = float.MaxValue; int bi = -1;
                    foreach (int l in low)
                    {
                        float x = px - v[l].x - d[l].x, yy = py - v[l].y - d[l].y, z = pz - v[l].z - d[l].z;
                        float q = x * x + yy * yy + z * z;
                        if (q < best) { best = q; bi = l; }
                    }
                    var a = Sub(v[u], v[bi]);
                    float open = Len(a);
                    if (open <= 0.5f * top || a.y <= 0f || Math.Sqrt(best) >= meet * open) continue;
                    float k = 1f / (open * open);
                    us.Add(u); ls.Add(bi); ax.Add(new Vector3(a.x * k, a.y * k, a.z * k));
                }
                if (us.Count < 3) return null;
                int step = (us.Count + MaxPerSide - 1) / MaxPerSide, n = (us.Count + step - 1) / step;
                r.upper[side] = new int[n]; r.lower[side] = new int[n]; r.axis[side] = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    r.upper[side][i] = us[i * step]; r.lower[side][i] = ls[i * step]; r.axis[side][i] = ax[i * step];
                }
            }
            return r;
        }

        /// <summary>Part of the eye opening a shape takes away on one side: 0 = none, 1 = closed, below 0 = opens wider.</summary>
        internal float Closure(Vector3[] delta, int side)
        {
            float sum = 0f;
            var u = upper[side]; var l = lower[side]; var ax = axis[side];
            for (int i = 0; i < u.Length; i++)
            {
                Vector3 a = delta[u[i]], b = delta[l[i]];
                sum -= (a.x - b.x) * ax[i].x + (a.y - b.y) * ax[i].y + (a.z - b.z) * ax[i].z;
            }
            float c = sum / u.Length;
            // A shape made to close the eye counts as exactly closed, so a single shape at 100% is never changed.
            if (c >= 0.85f) return 1f;
            return Math.Abs(c) < 0.02f ? 0f : Math.Max(c, -1f);
        }

        private static bool OnSide(Vector3 p, int side) { return side == 0 ? p.x < 0f : p.x > 0f; }
        private static Vector3 Sub(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
        private static float Len(Vector3 a) { return (float)Math.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z); }
    }

    internal static class StackRule
    {
        private const float Tolerance = 0.02f;

        /// <summary>
        /// w = weight (0..1), c0/c1 = closure on either side, scale = result factor per shape. Returns false when nothing is
        /// over-closed. Shapes that close both eyes keep their weight first; one-eyed shapes (wink) give way, so the other
        /// eye keeps its expression. Everything is continuous in the weights, so there are no jumps during playback.
        /// </summary>
        internal static bool Solve(float[] w, float[] c0, float[] c1, float[] scale, int n, float limit)
        {
            float both0 = 0f, both1 = 0f, one0 = 0f, one1 = 0f, cap0 = limit, cap1 = limit;
            for (int i = 0; i < n; i++)
            {
                scale[i] = 1f;
                float a = Math.Max(c0[i], 0f) * w[i], b = Math.Max(c1[i], 0f) * w[i];
                cap0 -= Math.Min(c0[i], 0f) * w[i];
                cap1 -= Math.Min(c1[i], 0f) * w[i];
                if (OneEyed(c0[i], c1[i]))
                {
                    if (c0[i] > c1[i]) one0 += a; else one1 += b;
                }
                else { both0 += a; both1 += b; }
            }
            if (both0 + one0 <= cap0 + Tolerance && both1 + one1 <= cap1 + Tolerance) return false;
            float sb = 1f;
            if (both0 > cap0) sb = Math.Min(sb, cap0 / both0);
            if (both1 > cap1) sb = Math.Min(sb, cap1 / both1);
            float s0 = one0 > 0f ? Clamp01((cap0 - sb * both0) / one0) : 1f;
            float s1 = one1 > 0f ? Clamp01((cap1 - sb * both1) / one1) : 1f;
            for (int i = 0; i < n; i++)
            {
                if (c0[i] <= 0f && c1[i] <= 0f) continue;
                scale[i] = !OneEyed(c0[i], c1[i]) ? sb : c0[i] > c1[i] ? s0 : s1;
            }
            return true;
        }

        private static bool OneEyed(float a, float b) { return Math.Abs(Math.Max(a, 0f) - Math.Max(b, 0f)) > 0.5f; }
        private static float Clamp01(float x) { return x < 0f ? 0f : x > 1f ? 1f : x; }
    }

    internal static class ShapeNames
    {
        /// <summary>"eye_line_u.elu00_winkl_op" and "eye_face.f00_winkl_op" both give "winkl_op".</summary>
        internal static string Suffix(string name)
        {
            int dot = name.LastIndexOf('.');
            if (dot >= 0) name = name.Substring(dot + 1);
            int us = name.IndexOf('_');
            return us >= 0 ? name.Substring(us + 1) : name;
        }

        internal static bool NotEye(string name)
        {
            return name.StartsWith("kuti", StringComparison.OrdinalIgnoreCase) || name.StartsWith("mayuge", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Closure from the standard names, for heads whose eyelids cannot be measured.</summary>
        internal static void Guess(string name, out float c0, out float c1)
        {
            string s = Suffix(name);
            c0 = c1 = 0f;
            if (s.StartsWith("winkl") || s.StartsWith("gyul")) c0 = 1f;
            else if (s.StartsWith("winkr") || s.StartsWith("gyur")) c1 = 1f;
            else if (s == "def_cl" || s == "egao_cl" || s == "gyu_cl" || s == "gyu02_cl") c0 = c1 = 1f;
        }
    }
}
