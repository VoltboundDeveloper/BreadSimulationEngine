using Silk.NET.Maths;
using Silk.NET.Vulkan;
using BreadEngine.Engine;
using BreadEngine.Graphics;
using BreadEngine.Vulkan;
using BreadEngine.Compute;

namespace BreadEngine.MainGame
{
    public class OverworldScene : Scene
    {
        public UBOData uboData = default;
        public Camera camera;

        public List<Mesh> sceneMeshes = new List<Mesh>();
        public Mesh totalSceneMesh = new Mesh
        (
            new List<Vertex>(),
            new List<int>(),
            RenderFace.FrontFace,

            position: new Vector3D<float>(0f, 0f, 0f),
            rotation: new Vector3D<float>(0f, 0f, 0f),
            scale: new Vector3D<float>(1f, 1f, 1f)
        );

        public uint pointCount = 0;

        public float skyboxScale = 1000f;
        public Skybox skybox;

        // ---------- N-Body Gravity Simulator ----------
        public Body[] bodies;

        public SSBO<Body> bodyBuffer;

        public ComputeShader nBodyShader;

        public ComputePipeline nBodyPipeline;

        // ---------- Game of Life ----------
        public uint size = 100;
        public bool[,] currentEntities;
        public bool[,] nextEntities;
        public uint[,] currentEntitiesGPU;
        public override void Load()
        {
            Helper.WriteLog("Loading OverworldScene...");
            camera = new Camera(new Vector3D<float>(0f, 0f, 0f), Helper.DegreesToRadians(110f), 10f, 0.75f, skyboxScale);
            skybox = new Skybox(skyboxScale, new Vector3D<float>(0f, 0f, 0f), camera);
            InitNBodyGravitySimulator(5000);
            InitGameOfLife(3000);
            Helper.WriteLog("OverworldScene loaded successfully...");
        }

        public void LoadCompute()
        {
            Helper.WriteLog("Loading Compute for OverworldScene...");
            SlimeMoidGPU.Init(new Vector3D<uint>(100, 100, 100));

            GameOfLifeGPU.Init(size);

            Helper.WriteLog("Compute for OverworldScene loaded successfully...");
        }

        public override void Update()
        {
            pointCount = 0;
            sceneMeshes.Clear();
            sceneMeshes.Add(skybox.mesh);

            /*
            sceneMeshes.Add(slimeMesh);
            sceneMeshes.Add(testSphereMesh);
            */

            UpdateTotalSceneMesh();

            RunSlimeMoidGPU();
            

            // RunNBodyGravitySimulatorGPU();
            // RenderBodies();

            // GameOfLifeCPUMultiThreading();
            // RenderGameOfLife();

            // UploadGameOfLifeGPU(currentEntitiesGPU);
            // RunGameOfLifeGPU();
            // DownloadGameOfLifeGPU();
            // RenderGameOfLifeGPU();

            // currentEntitiesGPU = GameOfLifeGPU.Run(currentEntitiesGPU);
            // RenderGameOfLifeGPU();

            camera.Update();
        }

        public override void Render()
        {
            uboData.Model = Matrix4X4<float>.Identity * Matrix4X4.CreateFromAxisAngle(new Vector3D<float>(0, 0, 1), Helper.DegreesToRadians(0));
            uboData.View = camera.GetViewMatrix();
            uboData.Proj = camera.GetProjectionMatrix(VulkanManager.swapChainExtent);
        }

        public override void Unload()
        {
            
        }

        public void UpdateTotalSceneMesh()
        {
            List<Vertex> vertices = new List<Vertex>();
            List<int> indices = new List<int>();

            int offset = 0;
            foreach (Mesh mesh in sceneMeshes)
            {
                vertices.AddRange(mesh.finaleVertices);
                foreach (int index in mesh.finaleIndices)
                {
                    indices.Add(index + offset);
                }
                offset += mesh.finaleVertices.Count;
            }

            totalSceneMesh.vertices = vertices;
            totalSceneMesh.indices = indices;
        }

        public void AddPoint(Vector3D<float> position, Vector3D<float> color)
        {
            totalSceneMesh.vertices.Add(new Vertex() { pos = position, color = color, textCoord = new Vector2D<float>(0f, 0f) });
            pointCount += 1;
        }

        public void RunSlimeMoidGPU()
        {
            if (SlimeMoidGPU.IsReady)
            {
                SlimeMoidGPU.Step();

                uint[,,] slimes = SlimeMoidGPU.DownloadSlimes();
                float[,,] pheromones = SlimeMoidGPU.DownloadPheromones();

                for (int x = 0; x < SlimeMoidGPU.SizeX; x++)
                {
                    for (int y = 0; y < SlimeMoidGPU.SizeY; y++)
                    {
                        for (int z = 0; z < SlimeMoidGPU.SizeZ; z++)
                        {
                            if (slimes[x, y, z] > 0) AddPoint(new Vector3D<float>(x, y, z), new Vector3D<float>(0f, 1f, 1f));
                            if (pheromones[x, y, z] > 0f) AddPoint(new Vector3D<float>(x, y, z), new Vector3D<float>(1f, 1f, 1f));
                        }
                    }
                }
            }
        }

        public void InitNBodyGravitySimulator(uint count)
        {
            bodies = new Body[count];
            for (uint i = 0; i < count; i++)
            {
                bodies[i] = new Body()
                {
                    Position = new Vector3D<float>
                    (
                        (float)(Program.random.NextDouble() * 100.0 - 50.0),
                        (float)(Program.random.NextDouble() * 50.0 + 25.0),
                        (float)(Program.random.NextDouble() * 100.0 - 50.0)
                    ),

                    Velocity = new Vector3D<float>
                    (
                        (float)(Program.random.NextDouble() * 2.0 - 1.0) * 2f,
                        (float)(Program.random.NextDouble() * 2.0 - 1.0) * 2f,
                        (float)(Program.random.NextDouble() * 2.0 - 1.0) * 2f
                    ),

                    Mass = (float)(Program.random.NextDouble() * 10.0 + 1.0)
                };
            }
                bodyBuffer = new SSBO<Body>
                (
                    count,
                    MemoryPropertyFlags.HostVisibleBit |
                    MemoryPropertyFlags.HostCoherentBit
                );

                bodyBuffer.Upload(bodies);

                nBodyShader =
                    new ComputeShader(
                        "Shaders/Compute/NBody.spv");

                nBodyPipeline =
                    new ComputePipeline(
                        nBodyShader,
                        1
                    );

                nBodyPipeline.BindSSBO(
                    0,
                    bodyBuffer);
        }

        public void RenderBodies()
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                AddPoint(bodies[i].Position, Vector3D<float>.One);
            }
        }

        public void RunNBodyGravitySimulatorOneCPUThread()
        {
            const float G = 1.0f;

            const float deltaTime = 0.016f;

            for (int i = 0; i < bodies.Length; i++)
            {
                Vector3D<float> totalForce =
                    Vector3D<float>.Zero;

                for (int j = 0; j < bodies.Length; j++)
                {
                    if (i == j)
                        continue;

                    Vector3D<float> direction =
                        bodies[j].Position -
                        bodies[i].Position;

                    float distance =
                        direction.Length + 0.01f;

                    Vector3D<float> force =
                        Vector3D.Normalize(direction) *
                        (
                            G *
                            bodies[i].Mass *
                            bodies[j].Mass
                            /
                            (distance * distance)
                        );

                    totalForce += force;
                }

                Vector3D<float> acceleration =
                    totalForce /
                    bodies[i].Mass;

                bodies[i].Velocity +=
                    acceleration *
                    deltaTime;
            }

            for (int i = 0; i < bodies.Length; i++)
            {
                bodies[i].Position +=
                    bodies[i].Velocity *
                    deltaTime;

                if (bodies[i].Position.Y < 0f)
                {
                    bodies[i].Position.Y = 0f;

                    bodies[i].Velocity.Y =
                        -bodies[i].Velocity.Y * 0.75f;
                }
            }
        }

        public void RunNBodyGravitySimulatorMultipleCPUThread()
        {
            const float G = 1.0f;

            const float deltaTime = 0.016f;

            Parallel.For
            (
                0,
                bodies.Length,
                i =>
                {
                    Vector3D<float> totalForce =
                        Vector3D<float>.Zero;

                    for (int j = 0; j < bodies.Length; j++)
                    {
                        if (i == j)
                            continue;

                        Vector3D<float> direction =
                            bodies[j].Position -
                            bodies[i].Position;

                        float distance =
                            direction.Length + 0.01f;

                        Vector3D<float> force =
                            Vector3D.Normalize(direction) *
                            (
                                G *
                                bodies[i].Mass *
                                bodies[j].Mass
                                /
                                (distance * distance)
                            );

                        totalForce += force;
                    }

                    Vector3D<float> acceleration =
                        totalForce /
                        bodies[i].Mass;

                    bodies[i].Velocity +=
                        acceleration *
                        deltaTime;
                }
            );

            Parallel.For
            (
                0,
                bodies.Length,
                i =>
                {
                    bodies[i].Position +=
                        bodies[i].Velocity *
                        deltaTime;

                    if (bodies[i].Position.Y < 0f)
                    {
                        bodies[i].Position.Y = 0f;

                        bodies[i].Velocity.Y =
                            -bodies[i].Velocity.Y * 0.75f;
                    }
                }
            );
        }

        public void RunNBodyGravitySimulatorGPU()
        {
            const float G = 1.0f;

            const float deltaTime = 0.016f;

            Parallel.For
            (
                0,
                bodies.Length,
                i =>
                {
                    Vector3D<float> totalForce =
                        Vector3D<float>.Zero;

                    for (int j = 0; j < bodies.Length; j++)
                    {
                        if (i == j)
                            continue;

                        Vector3D<float> direction =
                            bodies[j].Position -
                            bodies[i].Position;

                        float distance =
                            direction.Length + 0.01f;

                        Vector3D<float> force =
                            Vector3D.Normalize(direction) *
                            (
                                G *
                                bodies[i].Mass *
                                bodies[j].Mass
                                /
                                (distance * distance)
                            );

                        totalForce += force;
                    }

                    Vector3D<float> acceleration =
                        totalForce /
                        bodies[i].Mass;

                    bodies[i].Velocity +=
                        acceleration *
                        deltaTime;
                }
            );

            Parallel.For
            (
                0,
                bodies.Length,
                i =>
                {
                    bodies[i].Position +=
                        bodies[i].Velocity *
                        deltaTime;

                    if (bodies[i].Position.Y < 0f)
                    {
                        bodies[i].Position.Y = 0f;

                        bodies[i].Velocity.Y =
                            -bodies[i].Velocity.Y * 0.75f;
                    }
                }
            );
        }

        public void InitGameOfLife(uint _size)
        {
            size = _size;
            nextEntities = new bool[size, size];
            currentEntities = new bool[size, size];
            for (uint x = 0; x < size; x++)
            {
                for (uint y = 0; y < size; y++)
                {
                    if (Random.Shared.Next(100) > 50) currentEntities[x, y] = true;
                    else currentEntities[x, y] = false;
                }
            }
        }

        public void RenderGameOfLife()
        {
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    if (currentEntities[x, y]) AddPoint(new Vector3D<float>(x, 0f, y), Vector3D<float>.One);
                }
            }
        }

        public void RenderGameOfLifeGPU()
        {
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    if (currentEntitiesGPU[x, y] > 0) AddPoint(new Vector3D<float>(x, 0f, y), Vector3D<float>.One);
                }
            }
        }

        public void GameOfLifeCPU()
        {
            for (uint x = 0; x < size; x++)
            {
                for (uint y = 0; y < size; y++)
                {
                    int neighbours = 0;

                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            if (dx == 0 && dy == 0)
                                continue;

                            int nx = (int)x + dx;

                            int ny = (int)y + dy;

                            if (nx < 0 || nx >= size)
                                continue;

                            if (ny < 0 || ny >= size)
                                continue;

                            if (currentEntities[nx, ny])
                                neighbours++;
                        }
                    }

                    if (currentEntities[x, y])
                    {
                        if (neighbours < 2)
                            nextEntities[x, y] = false;
                        else if (neighbours > 3)
                            nextEntities[x, y] = false;
                        else
                            nextEntities[x, y] = true;
                    }
                    else
                    {
                        if (neighbours == 3)
                            nextEntities[x, y] = true;
                        else
                            nextEntities[x, y] = false;
                    }
                }
            }

            bool[,] temp = currentEntities;

            currentEntities = nextEntities;

            nextEntities = temp;
        }

        public void GameOfLifeCPUMultiThreading()
        {
            bool[,] cur = currentEntities;   // chép ra biến cục bộ cho nhanh và an toàn
            bool[,] next = nextEntities;
            int n = (int)size;

            Parallel.For(0, n, x =>
            {
                for (int y = 0; y < n; y++)
                {
                    int neighbours = 0;

                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        if (nx < 0 || nx >= n) continue;

                        for (int dy = -1; dy <= 1; dy++)
                        {
                            if (dx == 0 && dy == 0) continue;

                            int ny = y + dy;
                            if (ny < 0 || ny >= n) continue;

                            if (cur[nx, ny]) neighbours++;
                        }
                    }

                    next[x, y] = cur[x, y]
                        ? (neighbours == 2 || neighbours == 3)   // ô sống: sống tiếp nếu có 2 hoặc 3 hàng xóm
                        : (neighbours == 3);                     // ô chết: hồi sinh nếu có đúng 3 hàng xóm
                }
            });

            // Parallel.For chỉ trả về khi mọi luồng đã xong, nên hoán đổi ở đây là an toàn
            bool[,] temp = currentEntities;
            currentEntities = nextEntities;
            nextEntities = temp;
        }
    }
}
