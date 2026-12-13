using Silk.NET.Maths;

namespace BreadEngine.MainGame
{
    public static class SlimeMoid
    {
        public static bool[,,] slimeMap = new bool[0, 0, 0];
        public static float[,,] pheromoneMap = new float[0, 0, 0];

        private static readonly Vector3D<int>[] Dirs =
        {
            new(1, 0, 0),
            new(-1, 0, 0),
            new(0, 1, 0),
            new(0, -1, 0),
            new(0, 0, 1),
            new(0, 0, -1)
        };

        public static void Init(Vector3D<uint> boxSize)
        {
            int sx = (int)boxSize.X;
            int sy = (int)boxSize.Y;
            int sz = (int)boxSize.Z;

            slimeMap = new bool[sx, sy, sz];
            pheromoneMap = new float[sx, sy, sz];

            for (int x = 0; x < sx; x++)
            {
                for (int y = 0; y < sy; y++)
                {
                    for (int z = 0; z < sz; z++)
                    {
                        bool hasSlime = Random.Shared.Next(100) < 25;
                        slimeMap[x, y, z] = hasSlime;
                        pheromoneMap[x, y, z] = hasSlime ? 1f : 0f;
                    }
                }
            }
        }

        public static void SimulateSlimes()
        {
            int sx = slimeMap.GetLength(0);
            int sy = slimeMap.GetLength(1);
            int sz = slimeMap.GetLength(2);
            if (sx == 0 || sy == 0 || sz == 0) return;

            bool[,,] nextMap = new bool[sx, sy, sz];

            for (int x = 0; x < sx; x++)
            {
                for (int y = 0; y < sy; y++)
                {
                    for (int z = 0; z < sz; z++)
                    {
                        if (!slimeMap[x, y, z])
                            continue;

                        int bestX = x;
                        int bestY = y;
                        int bestZ = z;
                        float bestPheromone = 0f;

                        bool useRandom = Random.Shared.Next(100) < 15;

                        if (!useRandom)
                        {
                            foreach (var dir in Dirs)
                            {
                                int nx = x + dir.X;
                                int ny = y + dir.Y;
                                int nz = z + dir.Z;

                                if (nx < 0 || nx >= sx || ny < 0 || ny >= sy || nz < 0 || nz >= sz)
                                    continue;

                                float p = pheromoneMap[nx, ny, nz];
                                if (p > bestPheromone)
                                {
                                    bestPheromone = p;
                                    bestX = nx;
                                    bestY = ny;
                                    bestZ = nz;
                                }
                            }
                        }

                        // Nếu không có hướng nào có pheromone dương hoặc rơi vào nhánh random -> chọn 1 ô lân cận hợp lệ
                        if (useRandom || bestPheromone <= 0f)
                        {
                            int startIdx = Random.Shared.Next(Dirs.Length);
                            for (int i = 0; i < Dirs.Length; i++)
                            {
                                var dir = Dirs[(startIdx + i) % Dirs.Length];
                                int nx = x + dir.X;
                                int ny = y + dir.Y;
                                int nz = z + dir.Z;

                                if (nx >= 0 && nx < sx && ny >= 0 && ny < sy && nz >= 0 && nz < sz)
                                {
                                    bestX = nx;
                                    bestY = ny;
                                    bestZ = nz;
                                    break;
                                }
                            }
                        }

                        // Chỉ chuyển sang ô mới nếu ô đó chưa có slime ở nextMap, nếu đã có thì giữ lại vị trí cũ
                        if (!nextMap[bestX, bestY, bestZ])
                        {
                            nextMap[bestX, bestY, bestZ] = true;
                        }
                        else if (!nextMap[x, y, z])
                        {
                            nextMap[x, y, z] = true;
                            bestX = x;
                            bestY = y;
                            bestZ = z;
                        }

                        pheromoneMap[bestX, bestY, bestZ] = MathF.Min(10f, pheromoneMap[bestX, bestY, bestZ] + 1f);
                    }
                }
            }

            slimeMap = nextMap;
        }

        public static void CalculatePheromones()
        {
            int sx = pheromoneMap.GetLength(0);
            int sy = pheromoneMap.GetLength(1);
            int sz = pheromoneMap.GetLength(2);
            if (sx == 0 || sy == 0 || sz == 0) return;

            float dtScale = Math.Clamp((float)Program.globalDeltaTime * 60f, 0f, 5f);
            float decayFactor = MathF.Pow(0.98f, dtScale);
            float diffuseRate = 0.05f * Math.Min(dtScale, 1f);

            float[,,] nextPheromone = new float[sx, sy, sz];

            for (int x = 0; x < sx; x++)
            {
                for (int y = 0; y < sy; y++)
                {
                    for (int z = 0; z < sz; z++)
                    {
                        float current = pheromoneMap[x, y, z] * decayFactor;
                        if (current < 0.001f)
                        {
                            nextPheromone[x, y, z] = 0f;
                            continue;
                        }

                        float share = (current * diffuseRate) / 6f;
                        float keep = current * (1f - diffuseRate);
                        nextPheromone[x, y, z] += keep;

                        foreach (var dir in Dirs)
                        {
                            int nx = x + dir.X;
                            int ny = y + dir.Y;
                            int nz = z + dir.Z;
                            if (nx >= 0 && nx < sx && ny >= 0 && ny < sy && nz >= 0 && nz < sz)
                            {
                                nextPheromone[nx, ny, nz] += share;
                            }
                        }
                    }
                }
            }

            pheromoneMap = nextPheromone;
        }
    }
}
