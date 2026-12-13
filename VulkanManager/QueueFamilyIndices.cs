using Silk.NET.Vulkan;

namespace BreadEngine.Vulkan
{
    public struct QueueFamilyIndices
    {
        public uint? GraphicsFamily { get; set; }
        public uint? PresentFamily { get; set; }
        public uint? ComputeFamily { get; set; }

        public bool IsCompleted()
        {
            return GraphicsFamily.HasValue && PresentFamily.HasValue && ComputeFamily.HasValue;
        }
    }
}
