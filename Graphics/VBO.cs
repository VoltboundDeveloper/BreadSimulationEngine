using Silk.NET.Vulkan;
using BreadEngine.Vulkan;

using Buffer = Silk.NET.Vulkan.Buffer;

namespace BreadEngine.Graphics
{
    public unsafe class VBO : IDisposable
    {
        public Buffer buffer;
        public DeviceMemory memory;
        public ulong size;

        public VBO(ulong size)
        {
            this.size = size;

            // Create buffer
            BufferCreateInfo bufferInfo = new BufferCreateInfo()
            {
                SType = StructureType.BufferCreateInfo,
                Size = size,
                Usage = BufferUsageFlags.TransferDstBit | BufferUsageFlags.VertexBufferBit,
                SharingMode = SharingMode.Exclusive
            };

            if (VulkanManager.vk.CreateBuffer(VulkanManager.device, in bufferInfo, null, out buffer) != Result.Success)
                Helper.ThrowException("Failed to create VBO...");

            // Get Buffer Memory Requirements
            VulkanManager.vk.GetBufferMemoryRequirements(VulkanManager.device, buffer, out MemoryRequirements memRequirements);

            MemoryAllocateInfo allocInfo = new MemoryAllocateInfo()
            {
                SType = StructureType.MemoryAllocateInfo,
                AllocationSize = memRequirements.Size,
                MemoryTypeIndex = GraphicsPipeline.FindMemoryType(memRequirements.MemoryTypeBits, MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit)
            };

            if (VulkanManager.vk.AllocateMemory(VulkanManager.device, in allocInfo, null, out memory) != Result.Success)
                Helper.ThrowException("Failed to allocate VBO...");

            VulkanManager.vk.BindBufferMemory(VulkanManager.device, buffer, memory, 0);
        }

        public void Dispose()
        {
            VulkanManager.vk.DestroyBuffer(VulkanManager.device, buffer, null);
            VulkanManager.vk.FreeMemory(VulkanManager.device, memory, null);
        }
    }
}
