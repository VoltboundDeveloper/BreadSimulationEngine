using Silk.NET.Vulkan;

namespace BreadEngine.Compute
{
    public static class ComputeTestTemplate2
    {
        public static SSBO<int> inputA;
        public static SSBO<int> inputB;
        public static SSBO<int> inputC;

        public static SSBO<int> output;

        public static ComputeShader computeShader;
        public static ComputePipeline computePipeline;

        public static void Run()
        {
            int[] a = new int[] { 1, 2, 3, 4 };
            int[] b = new int[] { 10, 20, 30, 40 };
            int[] c = new int[] { 100, 200, 300, 400 };

            inputA = new SSBO<int>((uint)a.Length, MemoryPropertyFlags.DeviceLocalBit);
            inputB = new SSBO<int>((uint)b.Length, MemoryPropertyFlags.DeviceLocalBit);
            inputC = new SSBO<int>((uint)c.Length, MemoryPropertyFlags.DeviceLocalBit);

            output = new SSBO<int>((uint)a.Length, MemoryPropertyFlags.DeviceLocalBit);

            inputA.Upload(a);
            inputB.Upload(b);
            inputC.Upload(c);

            computeShader = new ComputeShader("Shaders/Compute/ComputeTest2.spv");
            computePipeline = new ComputePipeline(computeShader, 4);

            computePipeline.BindSSBO(0, inputA);
            computePipeline.BindSSBO(1, inputB);
            computePipeline.BindSSBO(2, inputC);
            computePipeline.BindSSBO(3, output);

            computePipeline.Dispatch(1, 1, 1);

            int[] result = output.Download();

            foreach (int i in result)
            {
                Helper.WriteLog($"Compute Shader Result: {i}");
            }
        }

        public static void Dispose()
        {
            inputA.Dispose();
            inputB.Dispose();
            inputC.Dispose();
            output.Dispose();

            computePipeline.Dispose();
            computeShader.Dispose();
        }
    }
}
