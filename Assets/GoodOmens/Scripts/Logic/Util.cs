using System;
using System.Collections.Generic;
using UnityEngine;

namespace GoodOmens
{
    /// <summary>An axis-aligned rectangle in screen space (x right, y down), like a pygame Rect.</summary>
    public struct Box
    {
        public float x, y, w, h;

        public Box(float x, float y, float w, float h)
        {
            this.x = x; this.y = y; this.w = w; this.h = h;
        }

        public float Left => x;
        public float Right => x + w;
        public float Top => y;
        public float Bottom => y + h;
        public float CenterX => x + w / 2;
        public float CenterY => y + h / 2;

        public Box Move(float dx, float dy) => new Box(x + dx, y + dy, w, h);
        public Box Inflate(float dw, float dh) => new Box(x - dw / 2, y - dh / 2, w + dw, h + dh);
        public bool Contains(Vector2 p) => p.x >= x && p.x < x + w && p.y >= y && p.y < y + h;

        public static Box MidBottom(float cx, float bottom, float w, float h) => new Box(cx - w / 2, bottom - h, w, h);
        public static Box Centered(float cx, float cy, float w, float h) => new Box(cx - w / 2, cy - h / 2, w, h);
    }

    /// <summary>Anything that has a position and a collision radius.</summary>
    public abstract class Mob
    {
        public float x, y, r;
    }

    public static class U
    {
        public const float Tau = Mathf.PI * 2;
        public static System.Random Rng = new System.Random();

        public static float Clamp(float v, float lo, float hi) => Math.Max(lo, Math.Min(hi, v));
        public static float Hypot(float a, float b) => Mathf.Sqrt(a * a + b * b);
        public static float Dist(Mob a, Mob b) => Hypot(a.x - b.x, a.y - b.y);

        /// <summary>Python-style modulo: the result has the sign of the divisor.</summary>
        public static float Mod(float a, float m)
        {
            float r = a % m;
            return r < 0 ? r + m : r;
        }

        public static bool CircleHitsRect(float x, float y, float r, Box b)
        {
            float nx = Clamp(x, b.Left, b.Right), ny = Clamp(y, b.Top, b.Bottom);
            return (x - nx) * (x - nx) + (y - ny) * (y - ny) < r * r;
        }

        public static float Random() => (float)Rng.NextDouble();
        public static float Uniform(float a, float b) => a + (b - a) * (float)Rng.NextDouble();

        public static float Gauss(float mu, float sigma)
        {
            double u1 = 1.0 - Rng.NextDouble(), u2 = Rng.NextDouble();
            return mu + sigma * (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2 * Math.PI * u2));
        }

        public static T Choice<T>(IList<T> list) => list[Rng.Next(list.Count)];

        public static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

        public static Color32 Shade(Color32 c, int delta) =>
            C(Mathf.Clamp(c.r + delta, 0, 255), Mathf.Clamp(c.g + delta, 0, 255), Mathf.Clamp(c.b + delta, 0, 255), c.a);
    }
}
