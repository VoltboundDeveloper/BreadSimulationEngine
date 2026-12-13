using Silk.NET.Maths;

namespace BreadEngine.Engine
{
    public class Mesh
    {
        private List<Vertex> _vertices = new();

        private List<int> _indices = new();

        private Vector3D<float> _position;

        private Vector3D<float> _rotation;

        private Vector3D<float> _scale;

        public List<Vertex> vertices
        {
            get => _vertices;

            set
            {
                _vertices = value;

                RecalculateVertices();
            }
        }

        public List<int> indices
        {
            get => _indices;

            set
            {
                _indices = value;

                RecalculateIndices();
            }
        }

        public Vector3D<float> position
        {
            get => _position;

            set
            {
                _position = value;

                RecalculateVertices();
            }
        }

        public Vector3D<float> rotation
        {
            get => _rotation;

            set
            {
                _rotation = value;

                RecalculateVertices();
            }
        }

        public Vector3D<float> scale
        {
            get => _scale;

            set
            {
                _scale = value;

                RecalculateVertices();
            }
        }

        private RenderFace _renderFace;

        public RenderFace renderFace
        {
            get => _renderFace;

            set
            {
                _renderFace = value;

                RecalculateIndices();
            }
        }

        public List<Vertex> finaleVertices = new();

        public List<int> finaleIndices = new();

        public Mesh(
            List<Vertex> vertices,
            List<int> indices,
            RenderFace renderFace,
            Vector3D<float> position,
            Vector3D<float> rotation,
            Vector3D<float> scale)
        {
            _vertices = vertices;

            _indices = indices;

            _renderFace = renderFace;

            _position = position;

            _rotation = rotation;

            _scale = scale;

            RecalculateVertices();

            RecalculateIndices();
        }

        public void RecalculateVertices()
        {
            finaleVertices.Clear();

            Matrix4X4<float> scaleMatrix =
                Matrix4X4.CreateScale(scale);

            Matrix4X4<float> rotationMatrix =
                Matrix4X4.CreateRotationX(
                    Helper.DegreesToRadians(rotation.X))
                *
                Matrix4X4.CreateRotationY(
                    Helper.DegreesToRadians(rotation.Y))
                *
                Matrix4X4.CreateRotationZ(
                    Helper.DegreesToRadians(rotation.Z));

            Matrix4X4<float> translationMatrix =
                Matrix4X4.CreateTranslation(position);

            Matrix4X4<float> modelMatrix =
                scaleMatrix *
                rotationMatrix *
                translationMatrix;

            foreach (Vertex vertex in vertices)
            {
                finaleVertices.Add
                (
                    vertex with
                    {
                        pos =
                            Vector3D.Transform(
                                vertex.pos,
                                modelMatrix)
                    }
                );
            }
        }

        public void RecalculateIndices()
        {
            finaleIndices.Clear();

            if (renderFace == RenderFace.FrontFace)
            {
                finaleIndices.AddRange(indices);

                return;
            }

            List<int> flipped =
                new List<int>();

            for (int i = 0; i < indices.Count - 2; i += 3)
            {
                flipped.Add(indices[i + 2]);
                flipped.Add(indices[i + 1]);
                flipped.Add(indices[i]);
            }

            if (renderFace == RenderFace.BackFace)
            {
                finaleIndices.AddRange(flipped);

                return;
            }

            finaleIndices.AddRange(indices);

            finaleIndices.AddRange(flipped);
        }

        public Mesh Clone()
        {
            return new Mesh
            (
                [.. vertices],

                [.. indices],

                renderFace,

                position,

                rotation,

                scale
            );
        }
    }

    public enum RenderFace
    {
        FrontFace,

        BackFace,

        BothFace
    }
}
