using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace JSZW1000A.SubWindows
{
    internal static class PreviewDrawingHelpers
    {
        public static void DrawColorSideIndicator(Graphics graphic, IReadOnlyList<PointF> profile, bool colorDown)
        {
            if (profile.Count <= 1)
                return;

            PointF[] offsetProfile = BuildColorSidePolyline(profile, colorDown ? 1.0f : -1.0f, 4.0f);
            if (offsetProfile.Length <= 1)
                return;

            using GraphicsPath path = new();
            path.AddLines(offsetProfile);
            using Pen pen = new(Color.FromArgb(255, 138, 64), 1.25f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round,
            };
            graphic.DrawPath(pen, path);
        }

        private static PointF[] BuildColorSidePolyline(IReadOnlyList<PointF> profile, float side, float offset)
        {
            List<PointF> points = new(profile.Count);
            for (int i = 0; i < profile.Count; i++)
            {
                PointF normal = GetSmoothedNormal(profile, i, side);
                points.Add(new PointF(
                    profile[i].X + normal.X * offset,
                    profile[i].Y + normal.Y * offset));
            }

            return points.ToArray();
        }

        private static PointF GetSmoothedNormal(IReadOnlyList<PointF> profile, int index, float side)
        {
            PointF normal = PointF.Empty;
            if (index > 0 && TryGetSegmentNormal(profile[index - 1], profile[index], side, out PointF previousNormal))
                normal = Add(normal, previousNormal);

            if (index < profile.Count - 1 && TryGetSegmentNormal(profile[index], profile[index + 1], side, out PointF nextNormal))
                normal = Add(normal, nextNormal);

            float length = (float)Math.Sqrt(normal.X * normal.X + normal.Y * normal.Y);
            if (length <= 0.001f)
                return new PointF(0, side);

            return new PointF(normal.X / length, normal.Y / length);
        }

        private static bool TryGetSegmentNormal(PointF start, PointF end, float side, out PointF normal)
        {
            normal = PointF.Empty;
            float dx = end.X - start.X;
            float dy = end.Y - start.Y;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length <= 0.001f)
                return false;

            normal = new PointF(-dy / length * side, dx / length * side);
            return true;
        }

        private static PointF Add(PointF first, PointF second)
        {
            return new PointF(first.X + second.X, first.Y + second.Y);
        }
    }
}
