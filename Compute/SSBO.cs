using Silk.NET.Vulkan;
using BreadEngine.Vulkan;
using BreadEngine.Graphics;
using System.Runtime.CompilerServices;
using Buffer = Silk.NET.Vulkan.Buffer;
using SysBuffer = System.Buffer;

namespace BreadEngine.Compute
{
    public unsafe class SSBO<T> : IDisposable where T : unmanaged
    {
        public Buffer buffer;
        public DeviceMemory memory;
        public MemoryPropertyFlags memoryType;
        public STO sto;

        public uint count;
        public ulong size;

        public bool canMap => (memoryType & MemoryPropertyFlags.HostVisibleBit) != 0;

        public SSBO(uint count, MemoryPropertyFlags memoryType)
        {
            if (memoryType != MemoryPropertyFlags.DeviceLocalBit && memoryType != (MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit))
                Helper.ThrowException("Unsupported SSBO Memory Property Flag Type...");

            this.count = count;
            this.memoryType = memoryType;
            size = (ulong)(Unsafe.SizeOf<T>() * count);

            BufferCreateInfo bufferInfo = new BufferCreateInfo()
            {
                SType = StructureType.BufferCreateInfo,
                Size = size,
                Usage = BufferUsageFlags.VertexBufferBit | BufferUsageFlags.StorageBufferBit | BufferUsageFlags.TransferDstBit | BufferUsageFlags.TransferSrcBit,
                SharingMode = SharingMode.Exclusive
            };

            if (VulkanManager.vk.CreateBuffer(VulkanManager.device, in bufferInfo, null, out buffer) != Result.Success)
                Helper.ThrowException("Failed to create SSBO...");

            VulkanManager.vk.GetBufferMemoryRequirements(VulkanManager.device, buffer, out MemoryRequirements memRequirements);

            MemoryAllocateInfo allocInfo = new MemoryAllocateInfo()
            {
                SType = StructureType.MemoryAllocateInfo,
                AllocationSize = memRequirements.Size,
                MemoryTypeIndex = GraphicsPipeline.FindMemoryType(memRequirements.MemoryTypeBits, memoryType)
            };

            if (VulkanManager.vk.AllocateMemory(VulkanManager.device, in allocInfo, null, out memory) != Result.Success)
                Helper.ThrowException("Failed to allocate SSBO...");

            VulkanManager.vk.BindBufferMemory(VulkanManager.device, buffer, memory, 0);

            if (!canMap) sto = new STO(size);
        }

        public void Upload(T[] uploadData)
        {
            if (uploadData.Length > count) Helper.ThrowException("SSBO upload data exceeds buffer size...");

            if (canMap)
            {
                void* data;
                VulkanManager.vk.MapMemory(VulkanManager.device, memory, 0, size, 0, &data);

                fixed (T* uploadDataPtr = uploadData)
                {
                    SysBuffer.MemoryCopy(uploadDataPtr, data, size, (ulong)(Unsafe.SizeOf<T>() * uploadData.Length));
                }

                VulkanManager.vk.UnmapMemory(VulkanManager.device, memory);
                return;
            }

            sto.Upload(uploadData);
            sto.CopyBufferTo(buffer);
        }

        public T[] Download()
        {
            if (canMap)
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

            sto.CopyBufferFrom(buffer);
            return sto.Download<T>(count);
        }

        public void Dispose()
        {
            if (!canMap) sto.Dispose();

            VulkanManager.vk.DestroyBuffer(VulkanManager.device, buffer, null);
            VulkanManager.vk.FreeMemory(VulkanManager.device, memory, null);
        }
    }
}
