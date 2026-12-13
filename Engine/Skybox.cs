using Silk.NET.Maths;

namespace BreadEngine.Engine
{
    public class Skybox : Object
    {
        public Mesh mesh;
        public Camera camera;
        public Skybox(float scale, Vector3D<float> color, Camera camera)
        {
            this.camera = camera;

            mesh = new Mesh
            (
                vertices: new List<Vertex>()
                {
                    new Vertex() { pos = new Vector3D<float>(-0.5f, -0.5f, -0.5f), color = color, textCoord = new Vector2D<float>(0f, 0f) },
                    new Vertex() { pos = new Vector3D<float>( 0.5f, -0.5f, -0.5f), color = color, textCoord = new Vector2D<float>(1f, 0f) },
                    new Vertex() { pos = new Vector3D<float>( 0.5f,  0.5f, -0.5f), color = color, textCoord = new Vector2D<float>(1f, 1f) },
                    new Vertex() { pos = new Vector3D<float>(-0.5f,  0.5f, -0.5f), color = color, textCoord = new Vector2D<float>(0f, 1f) },
                    new Vertex() { pos = new Vector3D<float>(-0.5f, -0.5f,  0.5f), color = color, textCoord = new Vector2D<float>(0f, 0f) },
                    new Vertex() { pos = new Vector3D<float>( 0.5f, -0.5f,  0.5f), color = color, textCoord = new Vector2D<float>(1f, 0f) },
                    new Vertex() { pos = new Vector3D<float>( 0.5f,  0.5f,  0.5f), color = color, textCoord = new Vector2D<float>(1f, 1f) },
                    new Vertex() { pos = new Vector3D<float>(-0.5f,  0.5f,  0.5f), color = color, textCoord = new Vector2D<float>(0f, 1f) }
                },

                indices: new List<int>()
                {
                    // Front
                    4, 5, 6,
                    6, 7, 4,

                    // Back
                    0, 3, 2,
                    2, 1, 0,

                    // Left
                    0, 4, 7,
                    7, 3, 0,

                    // Right
                    1, 2, 6,
                    6, 5, 1,

                    // Top
                    3, 7, 6,
                    6, 2, 3,

                    // Bottom
                    0, 1, 5,
                    5, 4, 0
                },

                renderFace: RenderFace.BackFace,

                position: new Vector3D<float>() { X = 0f, Y = 0f, Z = 0f },
                rotation: new Vector3D<float>() { X = 0f, Y = 0f, Z = 0f },
                scale:    new Vector3D<float>() { X = scale, Y = scale, Z = scale }
            );
        }

        public override void OnSceneStart()
        {
            mesh.position = camera.position;
        }

        public override void Update()
        {
            mesh.position = camera.position;
        }

        public override void OnSceneClose()
        {
            mesh.position = camera.position;
        }

        public override void OnEnable()
        {
            
        }

        public override void OnDisable()
        {
            
        }
    }
}
