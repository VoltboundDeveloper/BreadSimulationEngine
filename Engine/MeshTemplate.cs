using Silk.NET.Maths;

namespace BreadEngine.Engine
{
    public static class MeshTemplate
    {
        public static readonly Mesh cube = new Mesh
        (
            vertices: new List<Vertex>()
            {
                new Vertex() { pos = new Vector3D<float>(-0.5f, -0.5f, -0.5f), color = new Vector3D<float>(1f, 1f, 1f), textCoord = new Vector2D<float>(0f, 0f) },
                new Vertex() { pos = new Vector3D<float>( 0.5f, -0.5f, -0.5f), color = new Vector3D<float>(1f, 1f, 1f), textCoord = new Vector2D<float>(1f, 0f) },
                new Vertex() { pos = new Vector3D<float>( 0.5f,  0.5f, -0.5f), color = new Vector3D<float>(1f, 1f, 1f), textCoord = new Vector2D<float>(1f, 1f) },
                new Vertex() { pos = new Vector3D<float>(-0.5f,  0.5f, -0.5f), color = new Vector3D<float>(1f, 1f, 1f), textCoord = new Vector2D<float>(0f, 1f) },
                new Vertex() { pos = new Vector3D<float>(-0.5f, -0.5f,  0.5f), color = new Vector3D<float>(1f, 1f, 1f), textCoord = new Vector2D<float>(0f, 0f) },
                new Vertex() { pos = new Vector3D<float>( 0.5f, -0.5f,  0.5f), color = new Vector3D<float>(1f, 1f, 1f), textCoord = new Vector2D<float>(1f, 0f) },
                new Vertex() { pos = new Vector3D<float>( 0.5f,  0.5f,  0.5f), color = new Vector3D<float>(1f, 1f, 1f), textCoord = new Vector2D<float>(1f, 1f) },
                new Vertex() { pos = new Vector3D<float>(-0.5f,  0.5f,  0.5f), color = new Vector3D<float>(1f, 1f, 1f), textCoord = new Vector2D<float>(0f, 1f) }
            },

            indices: new List<int>()
            {
                // Front (+Z)
                4, 5, 6,
                4, 6, 7,

                // Back (-Z)
                0, 2, 1,
                0, 3, 2,

                // Left (-X)
                0, 7, 3,
                0, 4, 7,

                // Right (+X)
                1, 2, 6,
                1, 6, 5,

                // Top (+Y)
                3, 7, 6,
                3, 6, 2,

                // Bottom (-Y)
                0, 1, 5,
                0, 5, 4
            },

            renderFace: RenderFace.FrontFace,

            position: new Vector3D<float>(0f, 0f, 0f),
            rotation: new Vector3D<float>(0f, 0f, 0f),
            scale: new Vector3D<float>(1f, 1f, 1f)
        );
    }
}
