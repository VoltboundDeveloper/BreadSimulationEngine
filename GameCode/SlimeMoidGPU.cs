using Silk.NET.Maths;
using Silk.NET.Vulkan;
using System.Runtime.InteropServices;
using BreadEngine.Compute;
using BreadEngine.Vulkan;

namespace BreadEngine.MainGame
{
    // Phải khớp 100% với block ParamsBuf trong shader (std430, toàn scalar 4 byte)
    [StructLayout(LayoutKind.Sequential)]
    public struct SlimeParams
    {
        public uint sizeX, sizeY, sizeZ, frame;
        public float decay, diffuse, randomChance, pad1;
    }

    public static class SlimeMoidGPU
    {
        private const MemoryPropertyFlags DeviceLocal = MemoryPropertyFlags.DeviceLocalBit;
        private const MemoryPropertyFlags HostVisible = MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit;

        // Ping-pong. slimeCur/pheroCur là buffer "hiện tại" (dùng để render)
        public static SSBO<uint> slimeCur, slimeNext;
        public static SSBO<float> pheroCur, pheroNext;
        private static SSBO<SlimeParams> paramsBuf;

        private static ComputeShader moveShader, pheroShader;
        private static ComputePipeline movePipeline, pheroPipeline;

        private static uint sx, sy, sz, cellCount, frame;
        private static uint groupsX, groupsY, groupsZ;

        // Tỉ lệ ô có slime lúc bắt đầu (0..1). Phải đặt TRƯỚC khi gọi Init().
        public static float initialSlimeDensity = 0.75f;

        // Xác suất mỗi slime đi ngẫu nhiên thay vì theo pheromone (0..1). Đổi được lúc đang chạy.
        public static float randomMoveChance = 0.5f;

        public static bool IsReady => cellCount != 0;
        public static uint SizeX => sx;
        public static uint SizeY => sy;
        public static uint SizeZ => sz;

        public static void Init(Vector3D<uint> boxSize)
        {
            Dispose();

            sx = boxSize.X; sy = boxSize.Y; sz = boxSize.Z;
            cellCount = sx * sy * sz;
            frame = 0;

            // local_size = 4x4x4 trong shader
            groupsX = (sx + 3) / 4;
            groupsY = (sy + 3) / 4;
            groupsZ = (sz + 3) / 4;

            slimeCur   = new SSBO<uint>(cellCount, DeviceLocal);
            slimeNext  = new SSBO<uint>(cellCount, DeviceLocal);
            pheroCur   = new SSBO<float>(cellCount, DeviceLocal);
            pheroNext  = new SSBO<float>(cellCount, DeviceLocal);
            paramsBuf  = new SSBO<SlimeParams>(1, HostVisible);

            // Dữ liệu ban đầu (index phẳng: x + sx * (y + sy * z), khớp shader)
            uint[] slimeInit = new uint[cellCount];
            float[] pheroInit = new float[cellCount];
            for (uint i = 0; i < cellCount; i++)
            {
                bool hasSlime = Random.Shared.NextSingle() < initialSlimeDensity;
                slimeInit[i] = hasSlime ? 7u : 0u;   // 7 = slime chưa đi hướng nào
                pheroInit[i] = hasSlime ? 1f : 0f;
            }

            slimeCur.Upload(slimeInit);
            pheroCur.Upload(pheroInit);
            slimeNext.Upload(new uint[cellCount]); // BẮT BUỘC phải = 0 ở frame đầu

            moveShader  = new ComputeShader("Shaders/Compute/SlimeMove.spv");
            pheroShader = new ComputeShader("Shaders/Compute/SlimePheromone.spv");
            movePipeline  = new ComputePipeline(moveShader, 4);
            pheroPipeline = new ComputePipeline(pheroShader, 5);
        }

        // Thay cho SimulateSlimes() + CalculatePheromones()
        public static void Step()
        {
            if (cellCount == 0) return;

            float dtScale = Math.Clamp((float)Program.globalDeltaTime * 60f, 0f, 5f);

            paramsBuf.Upload(new[]
            {
                new SlimeParams
                {
                    sizeX = sx, sizeY = sy, sizeZ = sz,
                    frame = frame++,
                    decay = MathF.Pow(0.98f, dtScale),
                    diffuse = 0.05f * MathF.Min(dtScale, 1f),
                    randomChance = Math.Clamp(randomMoveChance, 0f, 1f)
                }
            });

            // Pass 1: slime di chuyển
            movePipeline.BindSSBO(0, paramsBuf);
            movePipeline.BindSSBO(1, slimeCur);
            movePipeline.BindSSBO(2, slimeNext);
            movePipeline.BindSSBO(3, pheroCur);
            movePipeline.Dispatch(groupsX, groupsY, groupsZ);

            // Pass 2: thả pheromone + decay + khuếch tán, đồng thời xóa slimeCur
            // (Dispatch đã chờ fence nên pass 2 chắc chắn thấy kết quả pass 1)
            pheroPipeline.BindSSBO(0, paramsBuf);
            pheroPipeline.BindSSBO(1, slimeCur);
            pheroPipeline.BindSSBO(2, slimeNext);
            pheroPipeline.BindSSBO(3, pheroCur);
            pheroPipeline.BindSSBO(4, pheroNext);
            pheroPipeline.Dispatch(groupsX, groupsY, groupsZ);

            (slimeCur, slimeNext) = (slimeNext, slimeCur);
            (pheroCur, pheroNext) = (pheroNext, pheroCur);
        }

        // Tải về CPU dưới dạng mảng 3D [x, y, z] (GPU lưu phẳng với x chạy nhanh nhất)
        public static uint[,,] DownloadSlimes()
        {
            uint[] flat = slimeCur.Download();
            uint[,,] result = new uint[sx, sy, sz];

            int i = 0;
            for (int z = 0; z < sz; z++)
                for (int y = 0; y < sy; y++)
                    for (int x = 0; x < sx; x++)
                        result[x, y, z] = flat[i++];

            return result;
        }

        public static float[,,] DownloadPheromones()
        {
            float[] flat = pheroCur.Download();
            float[,,] result = new float[sx, sy, sz];

            int i = 0;
            for (int z = 0; z < sz; z++)
                for (int y = 0; y < sy; y++)
                    for (int x = 0; x < sx; x++)
                        result[x, y, z] = flat[i++];

            return result;
        }

        public static void Dispose()
        {
            if (cellCount == 0) return;

            VulkanManager.vk.DeviceWaitIdle(VulkanManager.device);

            movePipeline.Dispose();
            pheroPipeline.Dispose();
            moveShader.Dispose();
            pheroShader.Dispose();
            slimeCur.Dispose();
            slimeNext.Dispose();
            pheroCur.Dispose();
            pheroNext.Dispose();
            paramsBuf.Dispose();

            cellCount = 0;
        }
    }
}
