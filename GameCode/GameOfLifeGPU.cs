using Silk.NET.Vulkan;
using BreadEngine.Compute;

namespace BreadEngine.MainGame
{
    public static class GameOfLifeGPU
    {
        public static uint size;

        public static SSBO<uint> currentBuffer;

        public static SSBO<uint> nextBuffer;

        public static SSBO<uint> settingsBuffer;

        public static ComputeShader shader;

        public static ComputePipeline pipeline;

        public static void Init(uint _size)
        {
            size = _size;

            currentBuffer =
                new SSBO<uint>
                (
                    size * size,
                    MemoryPropertyFlags.HostVisibleBit |
                    MemoryPropertyFlags.HostCoherentBit
                );

            nextBuffer =
                new SSBO<uint>
                (
                    size * size,
                    MemoryPropertyFlags.HostVisibleBit |
                    MemoryPropertyFlags.HostCoherentBit
                );

            settingsBuffer =
                new SSBO<uint>
                (
                    1,
                    MemoryPropertyFlags.HostVisibleBit |
                    MemoryPropertyFlags.HostCoherentBit
                );

            settingsBuffer.Upload
            (
                [
                    size
                ]
            );

            shader =
                new ComputeShader(
                    "Shaders/Compute/GameOfLife.spv"
                );

            pipeline =
                new ComputePipeline(
                    shader,
                    3
                );

            pipeline.BindSSBO(
                0,
                currentBuffer
            );

            pipeline.BindSSBO(
                1,
                nextBuffer
            );

            pipeline.BindSSBO(
                2,
                settingsBuffer
            );
        }

        public static uint[,] Run(
            uint[,] current)
        {
            uint[] flattened =
                new uint[size * size];

            for (uint x = 0; x < size; x++)
            {
                for (uint y = 0; y < size; y++)
                {
                    flattened[y * size + x] =
                        current[x, y];
                }
            }

            currentBuffer.Upload(
                flattened
            );

            pipeline.Dispatch
            (
                (size + 15) / 16,
                (size + 15) / 16,
                1
            );

            uint[] result =
                nextBuffer.Download();

            uint[,] next =
                new uint[size, size];

            for (uint x = 0; x < size; x++)
            {
                for (uint y = 0; y < size; y++)
                {
                    next[x, y] =
                        result[y * size + x];
                }
            }

            return next;
        }
    }
}
