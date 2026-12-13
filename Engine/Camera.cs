using Silk.NET.Maths;
using Silk.NET.Vulkan;
using Silk.NET.Input;

namespace BreadEngine.Engine
{
    public class Camera : Object
    {
        public float speed;
        public float sensitivity;

        public Vector3D<float> position;
        public Vector3D<float> front = new Vector3D<float>(0, 0, -1);
        public Vector3D<float> up = new Vector3D<float>(0, 1, 0);
        public Vector3D<float> right = new Vector3D<float>(1, 0, 0);

        public float pitch;
        public float yaw = -90.0f;
        public bool firstMove = true;
        public Vector2D<float> lastPos;

        public float fov;
        public float viewDistance;

        public Camera(Vector3D<float> pos, float fov, float speed, float sens, float viewDistance)
        {
            position = pos;
            this.fov = fov;
            this.speed = speed;
            sensitivity = sens;
            this.viewDistance = viewDistance;
        }

        public override void OnSceneStart()
        {
            
        }

        public override void Update()
        {
            float velocity = speed * (float)Program.globalDeltaTime;

            if (Program.keyboard.IsKeyPressed(Key.W)) position += front * velocity;
            if (Program.keyboard.IsKeyPressed(Key.S)) position -= front * velocity;
            if (Program.keyboard.IsKeyPressed(Key.A)) position -= right * velocity;
            if (Program.keyboard.IsKeyPressed(Key.D)) position += right * velocity;
            if (Program.keyboard.IsKeyPressed(Key.Space)) position.Y += velocity;
            if (Program.keyboard.IsKeyPressed(Key.ShiftLeft)) position.Y -= velocity;

            Vector2D<float> mousePos = new Vector2D<float>(Program.mouse.Position.X, Program.mouse.Position.Y);
            if (firstMove)
            {
                lastPos = mousePos;
                firstMove = false;
            }
            else
            {
                var deltaX = mousePos.X - lastPos.X;
                var deltaY = mousePos.Y - lastPos.Y;
                lastPos = mousePos;

                yaw += deltaX * sensitivity;
                pitch -= deltaY * sensitivity;
            }

            UpdateVectors();
        }

        public override void OnSceneClose()
        {
            
        }

        public override void OnEnable()
        {
            
        }

        public override void OnDisable()
        {
            
        }

        public void UpdateVectors()
        {
            pitch = Math.Clamp(pitch, -89.99999f, 89.99999f);

            Vector3D<float> _front;
            _front.X = MathF.Cos(Helper.DegreesToRadians(yaw)) * MathF.Cos(Helper.DegreesToRadians(pitch));
            _front.Y = MathF.Sin(Helper.DegreesToRadians(pitch));
            _front.Z = MathF.Sin(Helper.DegreesToRadians(yaw)) * MathF.Cos(Helper.DegreesToRadians(pitch));
            front = Vector3D.Normalize(_front);

            right = Vector3D.Normalize(Vector3D.Cross(front, new Vector3D<float>(0, 1, 0)));
            up = Vector3D.Normalize(Vector3D.Cross(right, front));
        }

        public Matrix4X4<float> GetViewMatrix()
        {
            return Matrix4X4.CreateLookAt(position, position + front, up);
        }

        public Matrix4X4<float> GetProjectionMatrix(Extent2D swapChainExtent)
        {
            float aspect = swapChainExtent.Width / (float)swapChainExtent.Height;
            Matrix4X4<float> proj = Matrix4X4.CreatePerspectiveFieldOfView(fov, aspect, 0.1f, viewDistance);
            proj.M22 *= -1; // Vulkan chỉnh trục Y
            return proj;
        }
    }
}
