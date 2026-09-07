namespace JSZW1000A.SubWindows
{
    internal sealed class Workpiece3DSceneSnapshot
    {
        public const float DefaultDepthMillimeters = 1000.0f;

        private Workpiece3DSceneSnapshot(
            IReadOnlyList<PointF> nearProfile,
            IReadOnlyList<PointF> farProfile,
            float depth,
            float thickness,
            bool colorDown,
            bool isTapered)
        {
            NearProfile = nearProfile;
            FarProfile = farProfile;
            Depth = depth;
            Thickness = thickness;
            ColorDown = colorDown;
            IsTapered = isTapered;
        }

        public static Workpiece3DSceneSnapshot Empty { get; } =
            new(Array.Empty<PointF>(), Array.Empty<PointF>(), DefaultDepthMillimeters, 1.0f, false, false);

        public IReadOnlyList<PointF> NearProfile { get; }
        public IReadOnlyList<PointF> FarProfile { get; }
        public IReadOnlyList<PointF> Profile => NearProfile;
        public float Depth { get; }
        public float Thickness { get; }
        public bool ColorDown { get; }
        public bool IsTapered { get; }
        public bool ColoredFaceUsesPositiveNormal => ColorDown;
        public bool HasGeometry => NearProfile.Count > 1 && FarProfile.Count == NearProfile.Count;

        public static Workpiece3DSceneSnapshot FromOrder(MainFrm.OrderType order)
        {
            if (order.pxList == null || order.pxList.Count < 2)
                return Empty;

            float thickness = double.IsFinite(order.Thickness) && order.Thickness > 0.001
                ? (float)order.Thickness
                : 1.0f;
            float depth = order.isTaper
                && double.IsFinite(order.TaperLength)
                && order.TaperLength > 0.001
                    ? (float)order.TaperLength
                    : DefaultDepthMillimeters;
            PointF[] nearProfile = order.pxList.ToArray();
            IReadOnlyList<PointF> farProfile = order.isTaper
                ? BuildTaperProfile(order, nearProfile)
                : nearProfile.ToArray();
            return new Workpiece3DSceneSnapshot(
                nearProfile,
                farProfile,
                depth,
                thickness,
                order.当前显示色下,
                order.isTaper);
        }

        private static IReadOnlyList<PointF> BuildTaperProfile(
            MainFrm.OrderType order,
            IReadOnlyList<PointF> nearProfile)
        {
            List<PointF> farProfile = new(nearProfile.Count) { nearProfile[0] };
            PointF current = nearProfile[0];
            for (int segmentIndex = 0; segmentIndex < nearProfile.Count - 1; segmentIndex++)
            {
                PointF nearStart = nearProfile[segmentIndex];
                PointF nearEnd = nearProfile[segmentIndex + 1];
                float dx = nearEnd.X - nearStart.X;
                float dy = nearEnd.Y - nearStart.Y;
                float nearLength = MathF.Sqrt(dx * dx + dy * dy);
                if (nearLength < 0.0001f)
                {
                    farProfile.Add(current);
                    continue;
                }

                int longAngleIndex = segmentIndex + 1;
                double configuredWidth = longAngleIndex < order.lengAngle.Length
                    ? order.lengAngle[longAngleIndex].TaperWidth
                    : 0.0;
                float farLength = double.IsFinite(configuredWidth) && configuredWidth > 0.001
                    ? (float)configuredWidth
                    : nearLength;
                current = new PointF(
                    current.X + dx / nearLength * farLength,
                    current.Y + dy / nearLength * farLength);
                farProfile.Add(current);
            }

            return farProfile;
        }
    }

    internal sealed class Workpiece3DCameraState
    {
        private const float DefaultYaw = -35.0f;
        private const float DefaultPitch = 24.0f;
        private const float DefaultZoom = 1.0f;

        public float Yaw { get; private set; } = DefaultYaw;
        public float Pitch { get; private set; } = DefaultPitch;
        public float Zoom { get; private set; } = DefaultZoom;

        public void Rotate(float deltaX, float deltaY)
        {
            Yaw = NormalizeAngle(Yaw + deltaX * 0.55f);
            Pitch = Math.Clamp(Pitch + deltaY * 0.45f, -80.0f, 80.0f);
        }

        public void RotateQuarterTurn(bool clockwise)
        {
            Yaw = NormalizeAngle(Yaw + (clockwise ? 90.0f : -90.0f));
        }

        public void ZoomByWheelDelta(int delta)
        {
            if (delta == 0)
                return;

            float factor = delta > 0 ? 1.12f : 1.0f / 1.12f;
            Zoom = Math.Clamp(Zoom * factor, 0.35f, 4.0f);
        }

        public void Reset()
        {
            Yaw = DefaultYaw;
            Pitch = DefaultPitch;
            Zoom = DefaultZoom;
        }

        private static float NormalizeAngle(float angle)
        {
            while (angle > 180.0f)
                angle -= 360.0f;
            while (angle < -180.0f)
                angle += 360.0f;
            return angle;
        }
    }
}
