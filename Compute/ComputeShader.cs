using Silk.NET.Vulkan;
using BreadEngine.Vulkan;
using BreadEngine.Graphics;

namespace BreadEngine.Compute
{
    public unsafe class ComputeShader : IDisposable
    {
        public ShaderModule shaderModule;
        public string filePath;

        public ComputeShader(string filePath)
        {
            this.filePath = filePath;
            shaderModule = GraphicsPipeline.CreateShaderModule(File.ReadAllBytes(filePath));
        }

        public void Dispose()
        {
            VulkanManager.vk.DestroyShaderModule(VulkanManager.device, shaderModule, null);
        }
    }
}
