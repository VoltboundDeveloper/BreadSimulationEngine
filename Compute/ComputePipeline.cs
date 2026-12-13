using Silk.NET.Vulkan;
using Silk.NET.Core.Native;
using BreadEngine.Vulkan;
using BreadEngine.Graphics;

namespace BreadEngine.Compute
{
    public unsafe class ComputePipeline : IDisposable
    {
        public ComputeShader computeShader;
        public uint bindingCount;

        public DescriptorSetLayout descriptorSetLayout;
        public DescriptorPool descriptorPool;
        public DescriptorSet descriptorSet;
        public PipelineLayout pipelineLayout;
        public Pipeline computePipeline;

        private PipelineShaderStageCreateInfo pipelineShaderStageCreateInfo;

        public ComputePipeline(ComputeShader computeShader, uint bindingCount = 1)
        {
            this.computeShader = computeShader;
            this.bindingCount = bindingCount;

            pipelineShaderStageCreateInfo = new PipelineShaderStageCreateInfo()
            {
                SType = StructureType.PipelineShaderStageCreateInfo,
                Stage = ShaderStageFlags.ComputeBit,
                Module = computeShader.shaderModule,
                PName = (byte*)SilkMarshal.StringToPtr("main")
            };

            CreateDescriptorSetLayout();
            CreateDescriptorPool();
            AllocateDescriptorSet();
            CreatePipelineLayout();
            CreatePipeline();
        }

        private void CreateDescriptorSetLayout()
        {
            DescriptorSetLayoutBinding[] bindings = new DescriptorSetLayoutBinding[bindingCount];

            for (uint i = 0; i < bindingCount; i++)
            {
                bindings[i] = new DescriptorSetLayoutBinding()
                {
                    Binding = i,
                    DescriptorCount = 1,
                    DescriptorType = DescriptorType.StorageBuffer,
                    StageFlags = ShaderStageFlags.ComputeBit
                };
            }

            fixed (DescriptorSetLayoutBinding* bindingsPtr = bindings)
            {
                DescriptorSetLayoutCreateInfo descriptorSetLayoutCreateInfo = new DescriptorSetLayoutCreateInfo()
                {
                    SType = StructureType.DescriptorSetLayoutCreateInfo,
                    BindingCount = bindingCount,
                    PBindings = bindingsPtr
                };

                if (VulkanManager.vk.CreateDescriptorSetLayout(VulkanManager.device, in descriptorSetLayoutCreateInfo, null, out descriptorSetLayout) != Result.Success)
                    Helper.ThrowException("Failed to create Compute Descriptor Set Layout...");
            }
        }

        private void CreateDescriptorPool()
        {
            DescriptorPoolSize descriptorPoolSize = new DescriptorPoolSize()
            {
                Type = DescriptorType.StorageBuffer,
                DescriptorCount = bindingCount
            };

            DescriptorPoolCreateInfo descriptorPoolCreateInfo = new DescriptorPoolCreateInfo()
            {
                SType = StructureType.DescriptorPoolCreateInfo,
                PoolSizeCount = 1,
                MaxSets = 1,
                PPoolSizes = &descriptorPoolSize
            };

            if (VulkanManager.vk.CreateDescriptorPool(VulkanManager.device, in descriptorPoolCreateInfo, null, out descriptorPool) != Result.Success)
                Helper.ThrowException("Failed to create Compute Descriptor Pool...");
        }

        private void AllocateDescriptorSet()
        {
            DescriptorSetLayout layout = descriptorSetLayout;

            DescriptorSetAllocateInfo descriptorSetAllocateInfo = new DescriptorSetAllocateInfo()
            {
                SType = StructureType.DescriptorSetAllocateInfo,
                DescriptorPool = descriptorPool,
                DescriptorSetCount = 1,
                PSetLayouts = &layout
            };

            if (VulkanManager.vk.AllocateDescriptorSets(VulkanManager.device, in descriptorSetAllocateInfo, out descriptorSet) != Result.Success)
                Helper.ThrowException("Failed to allocate Compute Descriptor Set...");
        }

        private void CreatePipelineLayout()
        {
            DescriptorSetLayout layout = descriptorSetLayout;

            PipelineLayoutCreateInfo pipelineLayoutCreateInfo = new PipelineLayoutCreateInfo()
            {
                SType = StructureType.PipelineLayoutCreateInfo,
                SetLayoutCount = 1,
                PSetLayouts = &layout
            };

            if (VulkanManager.vk.CreatePipelineLayout(VulkanManager.device, in pipelineLayoutCreateInfo, null, out pipelineLayout) != Result.Success)
                Helper.ThrowException("Failed to create Compute Pipeline Layout...");
        }

        private void CreatePipeline()
        {
            ComputePipelineCreateInfo computePipelineCreateInfo = new ComputePipelineCreateInfo()
            {
                SType = StructureType.ComputePipelineCreateInfo,
                Stage = pipelineShaderStageCreateInfo,
                Layout = pipelineLayout
            };

            if (VulkanManager.vk.CreateComputePipelines(VulkanManager.device, default, 1, in computePipelineCreateInfo, null, out computePipeline) != Result.Success)
                Helper.ThrowException("Failed to create Compute Pipeline...");
        }

        public void BindSSBO<T>(uint binding, SSBO<T> ssbo) where T : unmanaged
        {
            DescriptorBufferInfo descriptorBufferInfo = new DescriptorBufferInfo()
            {
                Buffer = ssbo.buffer,
                Offset = 0,
                Range = ssbo.size
            };

            WriteDescriptorSet writeDescriptorSet = new WriteDescriptorSet()
            {
                SType = StructureType.WriteDescriptorSet,
                DstSet = descriptorSet,
                DstBinding = binding,
                DescriptorCount = 1,
                DescriptorType = DescriptorType.StorageBuffer,
                PBufferInfo = &descriptorBufferInfo
            };

            VulkanManager.vk.UpdateDescriptorSets(VulkanManager.device, 1, &writeDescriptorSet, 0, null);
        }

        public void Dispatch(uint x, uint y, uint z)
        {
            CommandBufferAllocateInfo commandBufferAllocateInfo = new CommandBufferAllocateInfo()
            {
                SType = StructureType.CommandBufferAllocateInfo,
                CommandPool = GraphicsPipeline.commandPool,
                Level = CommandBufferLevel.Primary,
                CommandBufferCount = 1
            };

            CommandBuffer commandBuffer;

            if (VulkanManager.vk.AllocateCommandBuffers(VulkanManager.device, in commandBufferAllocateInfo, out commandBuffer) != Result.Success)
                Helper.ThrowException("Failed to allocate Compute Command Buffer...");

            CommandBufferBeginInfo commandBufferBeginInfo = new CommandBufferBeginInfo()
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.OneTimeSubmitBit
            };

            if (VulkanManager.vk.BeginCommandBuffer(commandBuffer, in commandBufferBeginInfo) != Result.Success)
                Helper.ThrowException("Failed to begin Compute Command Buffer...");

            VulkanManager.vk.CmdBindPipeline(commandBuffer, PipelineBindPoint.Compute, computePipeline);
            VulkanManager.vk.CmdBindDescriptorSets(commandBuffer, PipelineBindPoint.Compute, pipelineLayout, 0, 1, in descriptorSet, 0, null);
            VulkanManager.vk.CmdDispatch(commandBuffer, x, y, z);

            if (VulkanManager.vk.EndCommandBuffer(commandBuffer) != Result.Success)
                Helper.ThrowException("Failed to record Compute Command Buffer...");

            FenceCreateInfo fenceCreateInfo = new FenceCreateInfo()
            {
                SType = StructureType.FenceCreateInfo
            };

            Fence fence;

            if (VulkanManager.vk.CreateFence(VulkanManager.device, in fenceCreateInfo, null, out fence) != Result.Success)
                Helper.ThrowException("Failed to create Compute Fence...");

            SubmitInfo submitInfo = new SubmitInfo()
            {
                SType = StructureType.SubmitInfo,
                CommandBufferCount = 1,
                PCommandBuffers = &commandBuffer
            };

            if (VulkanManager.vk.QueueSubmit(VulkanManager.graphicsQueue, 1, in submitInfo, fence) != Result.Success)
                Helper.ThrowException("Failed to submit Compute Command Buffer...");

            VulkanManager.vk.WaitForFences(VulkanManager.device, 1, in fence, true, ulong.MaxValue);
            VulkanManager.vk.DestroyFence(VulkanManager.device, fence, null);
            VulkanManager.vk.FreeCommandBuffers(VulkanManager.device, GraphicsPipeline.commandPool, 1, in commandBuffer);
        }

        public void Dispose()
        {
            VulkanManager.vk.DeviceWaitIdle(VulkanManager.device);

            computeShader.Dispose();

            VulkanManager.vk.DestroyPipeline(VulkanManager.device, computePipeline, null);
            VulkanManager.vk.DestroyPipelineLayout(VulkanManager.device, pipelineLayout, null);
            VulkanManager.vk.DestroyDescriptorPool(VulkanManager.device, descriptorPool, null);
            VulkanManager.vk.DestroyDescriptorSetLayout(VulkanManager.device, descriptorSetLayout, null);

            SilkMarshal.Free((nint)pipelineShaderStageCreateInfo.PName);
        }
    }
}
