using Silk.NET.Maths;
using System.Globalization;

namespace BreadEngine.Engine
{
    public static class ObjLoader
    {
        public static void LoadMesh(string filePath, out List<Vertex> vertices, out List<int> indices)
        {
            vertices = new List<Vertex>();

            indices = new List<int>();

            List<Vector3D<float>> positions = new List<Vector3D<float>>();

            List<Vector2D<float>> uvs = new List<Vector2D<float>>();

            string[] lines = File.ReadAllLines(filePath);

            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (line.StartsWith("#"))
                    continue;

                string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length == 0)
                    continue;

                switch (parts[0])
                {
                    case "v":

                        positions.Add
                        (
                            new Vector3D<float>
                            (
                                float.Parse(parts[1], CultureInfo.InvariantCulture),
                                float.Parse(parts[2], CultureInfo.InvariantCulture),
                                float.Parse(parts[3], CultureInfo.InvariantCulture)
                            )
                        );

                        break;

                    case "vt":

                        uvs.Add
                        (
                            new Vector2D<float>
                            (
                                float.Parse(parts[1], CultureInfo.InvariantCulture),
                                float.Parse(parts[2], CultureInfo.InvariantCulture)
                            )
                        );

                        break;

                    case "f":

                        for (int i = 1; i <= 3; i++)
                        {
                            string[] faceData =
                                parts[i].Split('/');

                            int vertexIndex =
                                int.Parse(faceData[0]) - 1;

                            int uvIndex =
                                faceData.Length > 1 &&
                                !string.IsNullOrWhiteSpace(faceData[1])
                                ?
                                int.Parse(faceData[1]) - 1
                                :
                                -1;

                            Vertex vertex =
                                new Vertex()
                                {
                                    pos =
                                        positions[vertexIndex],

                                    color =
                                        new Vector3D<float>
                                        (
                                            1f,
                                            1f,
                                            1f
                                        ),

                                    textCoord =
                                        uvIndex >= 0
                                        ?
                                        uvs[uvIndex]
                                        :
                                        new Vector2D<float>
                                        (
                                            0f,
                                            0f
                                        )
                                };

                            vertices.Add(vertex);

                            indices.Add(
                                vertices.Count - 1);
                        }

                        break;
                }
            }

            Helper.WriteLog
            (
                $"Loaded OBJ: {filePath} | Vertices: {vertices.Count} | Indices: {indices.Count}"
            );
        }
    }
}
