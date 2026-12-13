using System.Collections.Generic;
using UnityEngine;

namespace Wanxi.ComicTemplate {
    // Page layouts as convex quads in page pixels (origin at page centre, y up).
    // Corner order is always BL, TL, TR, BR. Dividers are tilted by the page's slant angle,
    // alternating direction so the page reads as a dynamic comic page rather than a grid.
    public static class ComicLayouts {
        public static readonly Vector2 PageSize = new Vector2(1600, 900);
        const float Margin = 26f;

        struct Line {
            public Vector2 Point, Dir;
            public Line(Vector2 point, Vector2 dir) { Point = point; Dir = dir; }
        }

        public static ComicLayout Resolve(ComicLayout layout, int count) {
            if (layout != ComicLayout.Auto) return layout;
            switch (count) {
                case 0:
                case 1: return ComicLayout.Single;
                case 2: return ComicLayout.TwoStacked;
                case 3: return ComicLayout.ThreeHero;
                default: return ComicLayout.Four;
            }
        }

        public static int Capacity(ComicLayout layout) {
            switch (layout) {
                case ComicLayout.Single: return 1;
                case ComicLayout.TwoStacked:
                case ComicLayout.TwoSide:
                case ComicLayout.TwoStagger: return 2;
                case ComicLayout.ThreeHero:
                case ComicLayout.ThreeSide:
                case ComicLayout.ThreeStrips: return 3;
                default: return 4;
            }
        }

        // Returns one quad per panel slot, in reading order.
        public static List<Vector2[]> Build(ComicLayout layout, float slantDegrees, float gutter) {
            float w = PageSize.x, h = PageSize.y;
            float t = Mathf.Tan(slantDegrees * Mathf.Deg2Rad);
            // Normalised-space directions for a tilted horizontal / vertical divider.
            Line H(float y, float sign) => new Line(new Vector2(.5f, y), new Vector2(1, t * w / h * sign));
            Line V(float x, float sign) => new Line(new Vector2(x, .5f), new Vector2(-t * h / w * sign, 1));
            var bottom = new Line(new Vector2(0, 0), Vector2.right);
            var top = new Line(new Vector2(0, 1), Vector2.right);
            var left = new Line(new Vector2(0, 0), Vector2.up);
            var right = new Line(new Vector2(1, 0), Vector2.up);

            var quads = new List<Line[]>(); // each: bottom, left, top, right
            switch (layout) {
                case ComicLayout.Single:
                    quads.Add(new[] { bottom, left, top, right });
                    break;
                case ComicLayout.TwoStacked: {
                    var d = H(.5f, 1);
                    quads.Add(new[] { d, left, top, right });
                    quads.Add(new[] { bottom, left, d, right });
                    break;
                }
                case ComicLayout.TwoSide: {
                    var d = V(.5f, 1);
                    quads.Add(new[] { bottom, left, top, d });
                    quads.Add(new[] { bottom, d, top, right });
                    break;
                }
                case ComicLayout.TwoStagger: {
                    // Two near-16:9 panels: upper left, then lower right overlapping its corner,
                    // so wide illustrations keep almost all of their picture.
                    var aBottom = new Line(new Vector2(0, .41f), Vector2.right);
                    var aRight = V(.63f, 1);
                    var bTop = new Line(new Vector2(0, .59f), Vector2.right);
                    var bLeft = V(.37f, 1);
                    quads.Add(new[] { aBottom, left, top, aRight });
                    quads.Add(new[] { bottom, bLeft, bTop, right });
                    break;
                }
                case ComicLayout.ThreeHero: {
                    var d = H(.42f, 1);
                    var v = V(.5f, 1);
                    quads.Add(new[] { d, left, top, right });
                    quads.Add(new[] { bottom, left, d, v });
                    quads.Add(new[] { bottom, v, d, right });
                    break;
                }
                case ComicLayout.ThreeSide: {
                    var v = V(.58f, 1);
                    var d = H(.5f, -1);
                    quads.Add(new[] { bottom, left, top, v });
                    quads.Add(new[] { d, v, top, right });
                    quads.Add(new[] { bottom, v, d, right });
                    break;
                }
                case ComicLayout.ThreeStrips: {
                    var a = V(.34f, 1);
                    var b = V(.67f, -1);
                    quads.Add(new[] { bottom, left, top, a });
                    quads.Add(new[] { bottom, a, top, b });
                    quads.Add(new[] { bottom, b, top, right });
                    break;
                }
                default: {
                    var d = H(.5f, 1);
                    var vt = V(.56f, 1);
                    var vb = V(.44f, -1);
                    quads.Add(new[] { d, left, top, vt });
                    quads.Add(new[] { d, vt, top, right });
                    quads.Add(new[] { bottom, left, d, vb });
                    quads.Add(new[] { bottom, vb, d, right });
                    break;
                }
            }

            var result = new List<Vector2[]>(quads.Count);
            var inner = new Vector2(w - Margin * 2, h - Margin * 2);
            foreach (var q in quads) {
                var corners = new[] {
                    Cross(q[0], q[1]), Cross(q[2], q[1]), Cross(q[2], q[3]), Cross(q[0], q[3])
                };
                for (int i = 0; i < 4; i++)
                    corners[i] = new Vector2((corners[i].x - .5f) * inner.x, (corners[i].y - .5f) * inner.y);
                result.Add(Inset(corners, gutter * .5f));
            }
            return result;
        }

        static Vector2 Cross(Line a, Line b) {
            float det = a.Dir.x * b.Dir.y - a.Dir.y * b.Dir.x;
            if (Mathf.Abs(det) < 1e-6f) return a.Point;
            var d = b.Point - a.Point;
            float s = (d.x * b.Dir.y - d.y * b.Dir.x) / det;
            return a.Point + a.Dir * s;
        }

        // Shrinks a clockwise (y-up) convex quad by moving every edge inwards by d.
        public static Vector2[] Inset(Vector2[] c, float d) {
            int n = c.Length;
            var lines = new Line[n];
            for (int i = 0; i < n; i++) {
                var e = (c[(i + 1) % n] - c[i]).normalized;
                var inward = new Vector2(e.y, -e.x);
                lines[i] = new Line(c[i] + inward * d, e);
            }
            var r = new Vector2[n];
            for (int i = 0; i < n; i++) r[i] = Cross(lines[(i + n - 1) % n], lines[i]);
            return r;
        }

        public static Rect Bounds(Vector2[] c) {
            Vector2 lo = c[0], hi = c[0];
            foreach (var p in c) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }

        public static Vector2 Centre(Vector2[] c) {
            var s = Vector2.zero;
            foreach (var p in c) s += p;
            return s / c.Length;
        }

        // 16:9 image covering the panel's bounds (plus overscan for parallax), cropped around focus.
        public static Rect Cover(Rect bounds, Texture texture, Vector2 focus, float overscan) {
            float aspect = texture != null && texture.height > 0 ? (float)texture.width / texture.height : 16f / 9f;
            var need = bounds.size + Vector2.one * overscan * 2;
            var size = need.x / need.y > aspect ? new Vector2(need.x, need.x / aspect) : new Vector2(need.y * aspect, need.y);
            // Slide the image so the focus point stays inside the panel, never exposing an edge.
            var slack = size - bounds.size;
            var min = new Vector2(bounds.xMin - slack.x * Mathf.Clamp01(focus.x), bounds.yMin - slack.y * Mathf.Clamp01(focus.y));
            return new Rect(min, size);
        }

        public static ComicEnter AutoEnter(Vector2[] quad, int slotCount) {
            if (slotCount <= 1) return ComicEnter.Pop;
            var c = Centre(quad);
            float nx = c.x / (PageSize.x * .5f), ny = c.y / (PageSize.y * .5f);
            if (Mathf.Abs(nx) >= Mathf.Abs(ny)) return nx < 0 ? ComicEnter.Left : ComicEnter.Right;
            return ny > 0 ? ComicEnter.Top : ComicEnter.Bottom;
        }
    }
}
