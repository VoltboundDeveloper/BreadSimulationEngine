using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using BreadEngine.Graphics;
using BreadEngine.Vulkan;
using BreadEngine.Compute;

using Silk.NET.Vulkan;

using Buffer = Silk.NET.Vulkan.Buffer;
using TextureImage = SixLabors.ImageSharp.Image;
using Image = Silk.NET.Vulkan.Image;

namespace BreadEngine.Engine
{
    public unsafe class Texture : IDisposable
    {
        public Image<Rgba32> image;
        public byte[] pixels;

        public STO sto;

        public Image textureImage;
        public DeviceMemory textureImageMemory;

        public Texture(string path)
        {
            image = TextureImage.Load<Rgba32>(path);
            pixels = new byte[image.Width * image.Height * image.PixelType.BitsPerPixel / 8];
            image.CopyPixelDataTo(pixels);

            sto = new STO((ulong)pixels.Length);

            void* data;
            VulkanManager.vk.MapMemory(VulkanManager.device, sto.memory, 0, (ulong)pixels.Length, 0, &data);
            image.CopyPixelDataTo(new Span<byte>(data, pixels.Length));
            VulkanManager.vk.UnmapMemory(VulkanManager.device, sto.memory);

            CreateImage((uint)image.Width, (uint)image.Height, Format.R8G8B8A8Srgb, ImageTiling.Optimal,
                ImageUsageFlags.TransferDstBit | ImageUsageFlags.SampledBit, MemoryPropertyFlags.DeviceLocalBit,
                ref textureImage, ref textureImageMemory);

            TransitionImageLayout(textureImage, Format.R8G8B8A8Srgb, ImageLayout.Undefined, ImageLayout.TransferDstOptimal);
            CopyBufferToImage(sto.buffer, textureImage, (uint)image.Width, (uint)image.Height);
            TransitionImageLayout(textureImage, Format.R8G8B8A8Srgb, ImageLayout.TransferDstOptimal, ImageLayout.ShaderReadOnlyOptimal);
        }

        public void Dispose()
        {
            sto.Dispose();
            VulkanManager.vk.DestroyImage(VulkanManager.device, textureImage, null);
            VulkanManager.vk.FreeMemory(VulkanManager.device, textureImageMemory, null);
        }

        public static void CreateImage(uint width, uint height, Format format, ImageTiling tiling, ImageUsageFlags usage,
            MemoryPropertyFlags properties,ref Image image, ref DeviceMemory imageMemory)
        {
            ImageCreateInfo imageInfo = new()
            {
                SType = StructureType.ImageCreateInfo,
                ImageType = ImageType.Type2D,
                Extent =
                {
                    Width = width,
                    Height = height,
                    Depth = 1,
                },
                MipLevels = 1,
                ArrayLayers = 1,
                Format = format,
                Tiling = tiling,
                InitialLayout = ImageLayout.Undefined,
                Usage = usage,
                Samples = SampleCountFlags.Count1Bit,
                SharingMode = SharingMode.Exclusive,
            };

            fixed (Image* imagePtr = &image)
            {
                if (VulkanManager.vk.CreateImage(VulkanManager.device, in imageInfo, null, imagePtr) != Result.Success)
                    Helper.ThrowException("Failed to create Image...");
            }

            VulkanManager.vk.GetImageMemoryRequirements(VulkanManager.device, image, out MemoryRequirements memRequirements);

            MemoryAllocateInfo allocInfo = new()
            {
                SType = StructureType.MemoryAllocateInfo,
                AllocationSize = memRequirements.Size,
                MemoryTypeIndex = GraphicsPipeline.FindMemoryType(memRequirements.MemoryTypeBits, properties),
            };

            fixed (DeviceMemory* imageMemoryPtr = &imageMemory)
            {
                if (VulkanManager.vk.AllocateMemory(VulkanManager.device, in allocInfo, null, imageMemoryPtr) != Result.Success)
                    Helper.ThrowException("Failed to allocate Image Memory...");
            }

            VulkanManager.vk.BindImageMemory(VulkanManager.device, image, imageMemory, 0);
        }

        public static CommandBuffer BeginSingleTimeCommands()
        {
            CommandBufferAllocateInfo allocateInfo = new()
            {
                SType = StructureType.CommandBufferAllocateInfo,
                Level = CommandBufferLevel.Primary,
                CommandPool = GraphicsPipeline.commandPool,
                CommandBufferCount = 1,
            };

            VulkanManager.vk.AllocateCommandBuffers(VulkanManager.device, in allocateInfo, out CommandBuffer commandBuffer);

            CommandBufferBeginInfo beginInfo = new()
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit,
            };

            VulkanManager.vk.BeginCommandBuffer(commandBuffer, in beginInfo);

            return commandBuffer;
        }

        public static void EndSingleTimeCommands(CommandBuffer commandBuffer)
        {
            VulkanManager.vk.EndCommandBuffer(commandBuffer);

            SubmitInfo submitInfo = new()
            {
                SType = StructureType.SubmitInfo,
                CommandBufferCount = 1,
                PCommandBuffers = &commandBuffer,
            };

            VulkanManager.vk.QueueSubmit(VulkanManager.graphicsQueue, 1, in submitInfo, default);
            VulkanManager.vk.QueueWaitIdle(VulkanManager.graphicsQueue);

            VulkanManager.vk.FreeCommandBuffers(VulkanManager.device, GraphicsPipeline.commandPool, 1, in commandBuffer);
        }

        public static void TransitionImageLayout(Image image, Format format, ImageLayout oldLayout, ImageLayout newLayout)
        {
            CommandBuffer commandBuffer = BeginSingleTimeCommands();

            ImageMemoryBarrier barrier = new()
            {
                SType = StructureType.ImageMemoryBarrier,
                OldLayout = oldLayout,
                NewLayout = newLayout,
                SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
                DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
                Image = image,
                SubresourceRange =
                {
                    AspectMask = ImageAspectFlags.ColorBit,
                    BaseMipLevel = 0,
                    LevelCount = 1,
                    BaseArrayLayer = 0,
                    LayerCount = 1,
                }
            };

            PipelineStageFlags sourceStage;
            PipelineStageFlags destinationStage;

            if (oldLayout == ImageLayout.Undefined && newLayout == ImageLayout.TransferDstOptimal)
            {
                barrier.SrcAccessMask = 0;
                barrier.DstAccessMask = AccessFlags.TransferWriteBit;

                sourceStage = PipelineStageFlags.TopOfPipeBit;
                destinationStage = PipelineStageFlags.TransferBit;
            }
            else if (oldLayout == ImageLayout.TransferDstOptimal && newLayout == ImageLayout.ShaderReadOnlyOptimal)
            {
                barrier.SrcAccessMask = AccessFlags.TransferWriteBit;
                barrier.DstAccessMask = AccessFlags.ShaderReadBit;

                sourceStage = PipelineStageFlags.TransferBit;
                destinationStage = PipelineStageFlags.FragmentShaderBit;
            }
            else
            {
                Helper.ThrowException("Unsupported Layout Transition...");
                throw new Exception();
            }

            VulkanManager.vk.CmdPipelineBarrier(commandBuffer, sourceStage, destinationStage, 0, 0, null, 0, null, 1, in barrier);

            EndSingleTimeCommands(commandBuffer);
        }

        public static void CopyBufferToImage(Buffer buffer, Image image, uint width, uint height)
        {
            CommandBuffer commandBuffer = BeginSingleTimeCommands();

            BufferImageCopy region = new()
            {
                BufferOffset = 0,
                BufferRowLength = 0,
                BufferImageHeight = 0,
                ImageSubresource =
                {
                    AspectMask = ImageAspectFlags.ColorBit,
                    MipLevel = 0,
                    BaseArrayLayer = 0,
                    LayerCount = 1,
                },
                ImageOffset = new Offset3D(0, 0, 0),
                ImageExtent = new Extent3D(width, height, 1),

            };

            VulkanManager.vk.CmdCopyBufferToImage(commandBuffer, buffer, image, ImageLayout.TransferDstOptimal, 1, in region);

            EndSingleTimeCommands(commandBuffer);
        }
    }
}
