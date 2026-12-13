using Silk.NET.Vulkan;
using BreadEngine.Vulkan;
using BreadEngine.Graphics;
using System.Runtime.CompilerServices;
using Buffer = Silk.NET.Vulkan.Buffer;
using SysBuffer = System.Buffer;

namespace BreadEngine.Compute
{
    public unsafe class STO : IDisposable
    {
        public Buffer buffer;
        public DeviceMemory memory;
        public ulong size;

        public STO(ulong size)
        {
            this.size = size;

            BufferCreateInfo bufferInfo = new BufferCreateInfo()
            {
                SType = StructureType.BufferCreateInfo,
                Size = size,
                Usage = BufferUsageFlags.TransferSrcBit | BufferUsageFlags.TransferDstBit,
                SharingMode = SharingMode.Exclusive
            };

            if (VulkanManager.vk.CreateBuffer(VulkanManager.device, in bufferInfo, null, out buffer) != Result.Success)
                Helper.ThrowException("Failed to create Staging Buffer...");

            VulkanManager.vk.GetBufferMemoryRequirements(VulkanManager.device, buffer, out MemoryRequirements memRequirements);

            MemoryAllocateInfo allocateInfo = new MemoryAllocateInfo()
            {
                SType = StructureType.MemoryAllocateInfo,
                AllocationSize = memRequirements.Size,
                MemoryTypeIndex = GraphicsPipeline.FindMemoryType(memRequirements.MemoryTypeBits, MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit)
            };

            if (VulkanManager.vk.AllocateMemory(VulkanManager.device, in allocateInfo, null, out memory) != Result.Success)
                Helper.ThrowException("Failed to allocate Staging Buffer Memory...");

            VulkanManager.vk.BindBufferMemory(VulkanManager.device, buffer, memory, 0);
        }

        public void Upload<T>(T[] uploadData) where T : unmanaged
        {
            void* data;
            VulkanManager.vk.MapMemory(VulkanManager.device, memory, 0, size, 0, &data);

            fixed (T* uploadDataPtr = uploadData)
            {
                SysBuffer.MemoryCopy(uploadDataPtr, data, size, (ulong)(Unsafe.SizeOf<T>() * uploadData.Length));
            }

            VulkanManager.vk.UnmapMemory(VulkanManager.device, memory);
        }

        public T[] Download<T>(uint count) where T : unmanaged
        {
            T[] result = new T[count];
            void* data;

            VulkanManager.vk.MapMemory(VulkanManager.device, memory, 0, size, 0, &data);

            fixed (T* resultPtr = result)
            {
                SysBuffer.MemoryCopy(data, resultPtr, size, size);
            }

            VulkanManager.vk.UnmapMemory(VulkanManager.device, memory);
            return result;
        }

        public void CopyBufferTo(Buffer dstBuffer)
        {
            CommandBufferAllocateInfo allocateInfo = new CommandBufferAllocateInfo()
            {
                SType = StructureType.CommandBufferAllocateInfo,
                Level = CommandBufferLevel.Primary,
                CommandPool = GraphicsPipeline.commandPool,
                CommandBufferCount = 1
            };

            VulkanManager.vk.AllocateCommandBuffers(VulkanManager.device, in allocateInfo, out CommandBuffer commandBuffer);

            CommandBufferBeginInfo beginInfo = new CommandBufferBeginInfo()
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };

            VulkanManager.vk.BeginCommandBuffer(commandBuffer, in beginInfo);

            BufferCopy copyRegion = new BufferCopy()
            {
                Size = size
            };

            VulkanManager.vk.CmdCopyBuffer(commandBuffer, buffer, dstBuffer, 1, in copyRegion);
            VulkanManager.vk.EndCommandBuffer(commandBuffer);

            SubmitInfo submitInfo = new SubmitInfo()
            {
                SType = StructureType.SubmitInfo,
                CommandBufferCount = 1,
                PCommandBuffers = &commandBuffer
            };

            VulkanManager.vk.QueueSubmit(VulkanManager.graphicsQueue, 1, in submitInfo, default);
            VulkanManager.vk.QueueWaitIdle(VulkanManager.graphicsQueue);
            VulkanManager.vk.FreeCommandBuffers(VulkanManager.device, GraphicsPipeline.commandPool, 1, in commandBuffer);
        }

        public void CopyBufferFrom(Buffer srcBuffer)
        {
            CommandBufferAllocateInfo allocateInfo = new CommandBufferAllocateInfo()
            {
                SType = StructureType.CommandBufferAllocateInfo,
                Level = CommandBufferLevel.Primary,
                CommandPool = GraphicsPipeline.commandPool,
                CommandBufferCount = 1
            };

            VulkanManager.vk.AllocateCommandBuffers(VulkanManager.device, in allocateInfo, out CommandBuffer commandBuffer);

            CommandBufferBeginInfo beginInfo = new CommandBufferBeginInfo()
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };

            VulkanManager.vk.BeginCommandBuffer(commandBuffer, in beginInfo);

            BufferCopy copyRegion = new BufferCopy()
            {
                Size = size
            };

            VulkanManager.vk.CmdCopyBuffer(commandBuffer, srcBuffer, buffer, 1, in copyRegion);
            VulkanManager.vk.EndCommandBuffer(commandBuffer);

            SubmitInfo submitInfo = new SubmitInfo()
            {
                SType = StructureType.SubmitInfo,
                CommandBufferCount = 1,
                PCommandBuffers = &commandBuffer
            };

            VulkanManager.vk.QueueSubmit(VulkanManager.graphicsQueue, 1, in submitInfo, default);
            VulkanManager.vk.QueueWaitIdle(VulkanManager.graphicsQueue);
            VulkanManager.vk.FreeCommandBuffers(VulkanManager.device, GraphicsPipeline.commandPool, 1, in commandBuffer);
        }

        public void Dispose()
        {
            VulkanManager.vk.DestroyBuffer(VulkanManager.device, buffer, null);
            VulkanManager.vk.FreeMemory(VulkanManager.device, memory, null);
        }
    }
}
