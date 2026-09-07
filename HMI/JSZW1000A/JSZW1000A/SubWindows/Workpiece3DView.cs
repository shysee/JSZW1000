using System.Diagnostics;
using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;

namespace JSZW1000A.SubWindows
{
    public partial class SubOPAuto
    {
        private readonly Workpiece3DCameraState workpiece3DCamera = new();
        private Workpiece3DSceneSnapshot workpiece3DScene = Workpiece3DSceneSnapshot.Empty;
        private bool showWorkpiece3D;
        private bool workpiece3DDragging;
        private Point workpiece3DDragPoint;
        private bool workpiece3DRenderFailed;
        private double workpiece2DRotationDegrees;

        public void ToggleWorkpiece3D()
        {
            if (showWorkpiece3D)
            {
                showWorkpiece3D = false;
                glWorkpiece3D.Visible = false;
                panel1.Visible = true;
                panel1.BringToFront();
                panel1.Invalidate();
                return;
            }

            try
            {
                RefreshWorkpiece3DScene();
                glWorkpiece3D.Visible = true;
                glWorkpiece3D.MakeCurrent();
                showWorkpiece3D = true;
                panel1.Visible = false;
                glWorkpiece3D.BringToFront();
                glWorkpiece3D.Focus();
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"Workpiece 3D initialization failed: {ex}");
                showWorkpiece3D = false;
                try
                {
                    glWorkpiece3D.Visible = false;
                }
                catch (Exception hideException)
                {
                    Trace.WriteLine($"Workpiece 3D fallback failed to hide the control: {hideException}");
                }

                panel1.Visible = true;
                panel1.BringToFront();
                panel1.Invalidate();
                MessageBox.Show(
                    FindForm(),
                    Strings.Get(
                        "AutoView.Error.Preview3DUnavailable",
                        "3D预览不可用，请改用2D预览并检查显卡环境。"),
                    Strings.Get("Common.ErrorTitle", "错误"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        public void RotateWorkpieceView(bool clockwise)
        {
            if (showWorkpiece3D)
            {
                workpiece3DCamera.RotateQuarterTurn(clockwise);
                glWorkpiece3D.Invalidate();
                return;
            }

            workpiece2DRotationDegrees += clockwise ? 90.0 : -90.0;
            if (workpiece2DRotationDegrees >= 360.0 || workpiece2DRotationDegrees <= -360.0)
                workpiece2DRotationDegrees = 0.0;
            RefreshViewOnly();
        }

        private void RefreshWorkpiece3DScene()
        {
            workpiece3DScene = Workpiece3DSceneSnapshot.FromOrder(MainFrm.CurtOrder);
            workpiece3DRenderFailed = false;
            if (glWorkpiece3D.Visible)
                glWorkpiece3D.Invalidate();
        }

        private void glWorkpiece3D_Paint(object? sender, PaintEventArgs e)
        {
            try
            {
                glWorkpiece3D.MakeCurrent();
                GL.Viewport(0, 0, Math.Max(1, glWorkpiece3D.ClientSize.Width), Math.Max(1, glWorkpiece3D.ClientSize.Height));
                GL.ClearColor(0.025f, 0.035f, 0.045f, 1.0f);
                GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
                GL.Enable(EnableCap.DepthTest);
                GL.Disable(EnableCap.CullFace);

                ConfigureWorkpiece3DCamera();
                DrawWorkpiece3DReferenceGrid();
                DrawWorkpiece3DModel();
                glWorkpiece3D.SwapBuffers();
            }
            catch (Exception ex)
            {
                if (!workpiece3DRenderFailed)
                    Trace.WriteLine($"Workpiece 3D rendering failed: {ex}");
                workpiece3DRenderFailed = true;
            }
        }

        private void glWorkpiece3D_Resize(object? sender, EventArgs e)
        {
            if (glWorkpiece3D.Visible)
                glWorkpiece3D.Invalidate();
        }

        private void glWorkpiece3D_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            workpiece3DDragging = true;
            workpiece3DDragPoint = e.Location;
            glWorkpiece3D.Capture = true;
        }

        private void glWorkpiece3D_MouseMove(object? sender, MouseEventArgs e)
        {
            if (!workpiece3DDragging)
                return;

            workpiece3DCamera.Rotate(
                e.X - workpiece3DDragPoint.X,
                e.Y - workpiece3DDragPoint.Y);
            workpiece3DDragPoint = e.Location;
            glWorkpiece3D.Invalidate();
        }

        private void glWorkpiece3D_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            workpiece3DDragging = false;
            glWorkpiece3D.Capture = false;
        }

        private void glWorkpiece3D_MouseWheel(object? sender, MouseEventArgs e)
        {
            workpiece3DCamera.ZoomByWheelDelta(e.Delta);
            glWorkpiece3D.Invalidate();
        }

        private void ConfigureWorkpiece3DCamera()
        {
            GetWorkpiece3DBounds(out Vector3 center, out float radius);
            float aspect = glWorkpiece3D.ClientSize.Width
                / (float)Math.Max(1, glWorkpiece3D.ClientSize.Height);
            Matrix4 projection = Matrix4.CreatePerspectiveFieldOfView(
                MathHelper.DegreesToRadians(38.0f),
                aspect,
                Math.Max(0.1f, radius * 0.005f),
                Math.Max(100.0f, radius * 20.0f));

            float yaw = MathHelper.DegreesToRadians(workpiece3DCamera.Yaw);
            float pitch = MathHelper.DegreesToRadians(workpiece3DCamera.Pitch);
            float distance = radius * 3.1f / workpiece3DCamera.Zoom;
            Vector3 eye = center + new Vector3(
                MathF.Cos(pitch) * MathF.Cos(yaw),
                MathF.Sin(pitch),
                MathF.Cos(pitch) * MathF.Sin(yaw)) * distance;
            Matrix4 view = Matrix4.LookAt(eye, center, Vector3.UnitY);

            GL.MatrixMode(MatrixMode.Projection);
            GL.LoadMatrix(ref projection);
            GL.MatrixMode(MatrixMode.Modelview);
            GL.LoadMatrix(ref view);
        }

        private void GetWorkpiece3DBounds(out Vector3 center, out float radius)
        {
            if (!workpiece3DScene.HasGeometry)
            {
                center = Vector3.Zero;
                radius = 100.0f;
                return;
            }

            IEnumerable<PointF> allProfilePoints =
                workpiece3DScene.NearProfile.Concat(workpiece3DScene.FarProfile);
            float minX = allProfilePoints.Min(point => point.X);
            float minY = allProfilePoints.Min(point => point.Y);
            float maxX = allProfilePoints.Max(point => point.X);
            float maxY = allProfilePoints.Max(point => point.Y);
            center = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0);
            float width = Math.Max(1.0f, maxX - minX);
            float height = Math.Max(1.0f, maxY - minY);
            radius = Math.Max(20.0f, MathF.Sqrt(
                width * width + height * height
                + workpiece3DScene.Depth * workpiece3DScene.Depth) * 0.5f);
        }

        private void DrawWorkpiece3DReferenceGrid()
        {
            GetWorkpiece3DBounds(out Vector3 center, out float radius);
            float step = Math.Max(10.0f, MathF.Pow(10.0f, MathF.Floor(MathF.Log10(radius)) - 1.0f));
            float extent = MathF.Ceiling(radius * 1.4f / step) * step;
            float floorY = center.Y - radius * 0.8f;

            GL.LineWidth(1.0f);
            GL.Color3(0.12f, 0.16f, 0.19f);
            GL.Begin(PrimitiveType.Lines);
            for (float offset = -extent; offset <= extent; offset += step)
            {
                GL.Vertex3(center.X + offset, floorY, -extent);
                GL.Vertex3(center.X + offset, floorY, extent);
                GL.Vertex3(center.X - extent, floorY, offset);
                GL.Vertex3(center.X + extent, floorY, offset);
            }
            GL.End();
        }

        private void DrawWorkpiece3DModel()
        {
            if (!workpiece3DScene.HasGeometry)
                return;

            for (int i = 1; i < workpiece3DScene.NearProfile.Count; i++)
            {
                DrawWorkpiece3DPrism(
                    workpiece3DScene.NearProfile[i - 1],
                    workpiece3DScene.NearProfile[i],
                    workpiece3DScene.FarProfile[i - 1],
                    workpiece3DScene.FarProfile[i],
                    workpiece3DScene.Depth,
                    workpiece3DScene.Thickness,
                    workpiece3DScene.ColoredFaceUsesPositiveNormal);
            }
        }

        private static void DrawWorkpiece3DPrism(
            PointF nearStart,
            PointF nearEnd,
            PointF farStart,
            PointF farEnd,
            float depth,
            float thickness,
            bool coloredFaceUsesPositiveNormal)
        {
            float nearDx = nearEnd.X - nearStart.X;
            float nearDy = nearEnd.Y - nearStart.Y;
            float farDx = farEnd.X - farStart.X;
            float farDy = farEnd.Y - farStart.Y;
            float nearSegmentLength = MathF.Sqrt(nearDx * nearDx + nearDy * nearDy);
            float farSegmentLength = MathF.Sqrt(farDx * farDx + farDy * farDy);
            if (nearSegmentLength < 0.0001f && farSegmentLength < 0.0001f)
                return;

            float halfThickness = Math.Max(0.05f, thickness * 0.5f);
            if (nearSegmentLength < 0.0001f)
            {
                nearDx = farDx;
                nearDy = farDy;
                nearSegmentLength = farSegmentLength;
            }
            if (farSegmentLength < 0.0001f)
            {
                farDx = nearDx;
                farDy = nearDy;
                farSegmentLength = nearSegmentLength;
            }

            float nearNx = -nearDy / nearSegmentLength * halfThickness;
            float nearNy = nearDx / nearSegmentLength * halfThickness;
            float farNx = -farDy / farSegmentLength * halfThickness;
            float farNy = farDx / farSegmentLength * halfThickness;
            float z0 = -depth * 0.5f;
            float z1 = depth * 0.5f;
            Vector3[] vertices =
            {
                new(nearStart.X + nearNx, nearStart.Y + nearNy, z0),
                new(nearStart.X - nearNx, nearStart.Y - nearNy, z0),
                new(nearEnd.X - nearNx, nearEnd.Y - nearNy, z0),
                new(nearEnd.X + nearNx, nearEnd.Y + nearNy, z0),
                new(farStart.X + farNx, farStart.Y + farNy, z1),
                new(farStart.X - farNx, farStart.Y - farNy, z1),
                new(farEnd.X - farNx, farEnd.Y - farNy, z1),
                new(farEnd.X + farNx, farEnd.Y + farNy, z1),
            };

            Vector3 coloredFace = new(0.12f, 0.52f, 0.92f);
            Vector3 neutralFace = new(0.62f, 0.66f, 0.70f);
            Vector3 edgeFace = new(0.38f, 0.42f, 0.46f);

            GL.Begin(PrimitiveType.Quads);
            EmitFace(0, 1, 2, 3, edgeFace * 0.82f);
            EmitFace(4, 7, 6, 5, edgeFace);
            EmitFace(0, 4, 5, 1, edgeFace * 0.90f);
            EmitFace(3, 2, 6, 7, edgeFace * 0.90f);
            EmitFace(0, 3, 7, 4, coloredFaceUsesPositiveNormal ? coloredFace : neutralFace);
            EmitFace(1, 5, 6, 2, coloredFaceUsesPositiveNormal ? neutralFace : coloredFace);
            GL.End();

            GL.Color3(0.04f, 0.06f, 0.07f);
            GL.LineWidth(1.0f);
            GL.Begin(PrimitiveType.Lines);
            int[,] edges =
            {
                { 0, 1 }, { 1, 2 }, { 2, 3 }, { 3, 0 },
                { 4, 5 }, { 5, 6 }, { 6, 7 }, { 7, 4 },
                { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 },
            };
            for (int i = 0; i < edges.GetLength(0); i++)
            {
                GL.Vertex3(vertices[edges[i, 0]]);
                GL.Vertex3(vertices[edges[i, 1]]);
            }
            GL.End();

            void EmitFace(int a, int b, int c, int d, Vector3 color)
            {
                GL.Color3(color);
                GL.Vertex3(vertices[a]);
                GL.Vertex3(vertices[b]);
                GL.Vertex3(vertices[c]);
                GL.Vertex3(vertices[d]);
            }
        }
    }
}
