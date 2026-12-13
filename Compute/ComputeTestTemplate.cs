using Silk.NET.Vulkan;

namespace BreadEngine.Compute
{
    public static class ComputeTestTemplate
    {
        public static SSBO<int> ssbo;
        public static ComputeShader computeShader;
        public static ComputePipeline computePipeline;

        public static void Run()
        {
            ssbo = new SSBO<int>
            (
                4,
                MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit
            );

            List<int> initialData = new List<int>();
            for (int i = 1; i < 5; i++)
            {
                initialData.Add(i);
            }

            ssbo.Upload(initialData.ToArray());

            computeShader = new ComputeShader("Shaders/Compute/ComputeTest.spv");
            computePipeline = new ComputePipeline(computeShader);

            computePipeline.BindSSBO(0, ssbo);
            computePipeline.Dispatch(1, 1, 1);

            int[] result = ssbo.Download();

            foreach (int i in result)
            {
                Helper.WriteLog($"Compute Shader Result: {i}");
            }
        }

        public static void Dispose()
        {
            ssbo.Dispose();
            computePipeline.Dispose();
            computeShader.Dispose();
        }
    }
}