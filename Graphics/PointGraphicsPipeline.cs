using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

using BreadEngine.Vulkan;
using BreadEngine.Engine;

namespace BreadEngine.Graphics
{
    // Phần mở rộng của GraphicsPipeline: chỉ sở hữu pipeline vẽ điểm.
    // Mọi thứ còn lại (render pass, layout, gói lệnh, VBO, UBO, đồng bộ...) mượn từ GraphicsPipeline.
    // Không có DrawFrame riêng: GraphicsPipeline.RecordCommandBuffer gọi Record() trong cùng một khung hình.
    public static unsafe class PointGraphicsPipeline
    {
        public static Pipeline pointPipeline;
        private static bool created;

        // Gọi sau CreateGraphicsPipeline() (cần pipelineLayout và renderPass của lớp chính)
        public static void CreatePipeline()
        {
            Helper.WriteLog("Creating Point Pipeline...");

            // -------------------- Shader --------------------
            byte[] vertShaderCode = File.ReadAllBytes("Shaders/Triangle/TriangleVertexShader.spv");
            byte[] fragShaderCode = File.ReadAllBytes("Shaders/Triangle/PointFragmentShader.spv");
            ShaderModule vertShaderModule = GraphicsPipeline.CreateShaderModule(vertShaderCode);
            ShaderModule fragShaderModule = GraphicsPipeline.CreateShaderModule(fragShaderCode);

            PipelineShaderStageCreateInfo vertShaderStageInfo = new PipelineShaderStageCreateInfo()
            {
                SType = StructureType.PipelineShaderStageCreateInfo,
                Stage = ShaderStageFlags.VertexBit,
                Module = vertShaderModule,
                PName = (byte*)SilkMarshal.StringToPtr("main")
            };

            PipelineShaderStageCreateInfo fragShaderStageInfo = new PipelineShaderStageCreateInfo()
            {
                SType = StructureType.PipelineShaderStageCreateInfo,
                Stage = ShaderStageFlags.FragmentBit,
                Module = fragShaderModule,
                PName = (byte*)SilkMarshal.StringToPtr("main")
            };

            PipelineShaderStageCreateInfo* shaderStages = stackalloc PipelineShaderStageCreateInfo[]
            {
                vertShaderStageInfo,
                fragShaderStageInfo
            };

            // -------------------- Fixed Functions --------------------
            // Dynamic state
            DynamicState[] dynamicStates = new DynamicState[2]
            {
                DynamicState.Viewport,
                DynamicState.Scissor
            };

            PipelineDynamicStateCreateInfo dynamicState = new PipelineDynamicStateCreateInfo()
            {
                SType = StructureType.PipelineDynamicStateCreateInfo,
                DynamicStateCount = (uint)dynamicStates.Length
            };

            fixed (DynamicState* dynamicStatesPtr = dynamicStates)
            {
                dynamicState.PDynamicStates = dynamicStatesPtr;
            }

            // Vertex input
            VertexInputBindingDescription bindingDescription = Vertex.GetBindingDescription();
            VertexInputAttributeDescription[] attributeDescriptions = Vertex.GetAttributeDescriptions();

            PipelineVertexInputStateCreateInfo vertexInputInfo = new PipelineVertexInputStateCreateInfo()
            {
                SType = StructureType.PipelineVertexInputStateCreateInfo,
                VertexBindingDescriptionCount = 1,
                VertexAttributeDescriptionCount = (uint)attributeDescriptions.Length,
                PVertexBindingDescriptions = &bindingDescription
            };
            fixed (VertexInputAttributeDescription* attributeDescriptionsPtr = attributeDescriptions)
            {
                vertexInputInfo.PVertexAttributeDescriptions = attributeDescriptionsPtr;
            }

            // Input assembly
            PipelineInputAssemblyStateCreateInfo inputAssembly = new PipelineInputAssemblyStateCreateInfo()
            {
                SType = StructureType.PipelineInputAssemblyStateCreateInfo,
                Topology = PrimitiveTopology.PointList,
                PrimitiveRestartEnable = false
            };

            // Viewports and scissors
            Viewport viewport = new Viewport()
            {
                X = 0,
                Y = 0,
                Width = VulkanManager.swapChainExtent.Width,
                Height = VulkanManager.swapChainExtent.Height,
                MinDepth = 0,
                MaxDepth = 1,
            };

            Rect2D scissor = new Rect2D()
            {
                Offset = { X = 0, Y = 0 },
                Extent = VulkanManager.swapChainExtent,
            };

            PipelineViewportStateCreateInfo viewportState = new PipelineViewportStateCreateInfo()
            {
                SType = StructureType.PipelineViewportStateCreateInfo,
                ViewportCount = 1,
                PViewports = &viewport,
                ScissorCount = 1,
                PScissors = &scissor,
            };

            // Rasterizer
            PipelineRasterizationStateCreateInfo rasterizer = new PipelineRasterizationStateCreateInfo()
            {
                SType = StructureType.PipelineRasterizationStateCreateInfo,
                DepthClampEnable = false,
                RasterizerDiscardEnable = false,
                PolygonMode = PolygonMode.Fill,
                LineWidth = 1,
                CullMode = CullModeFlags.BackBit,
                FrontFace = FrontFace.CounterClockwise,
                DepthBiasEnable = false,
            };

            // Multisampling
            PipelineMultisampleStateCreateInfo multisampling = new PipelineMultisampleStateCreateInfo()
            {
                SType = StructureType.PipelineMultisampleStateCreateInfo,
                SampleShadingEnable = false,
                RasterizationSamples = SampleCountFlags.Count1Bit,
            };

            // Color blending
            PipelineColorBlendAttachmentState colorBlendAttachment = new PipelineColorBlendAttachmentState()
            {
                ColorWriteMask = ColorComponentFlags.RBit | ColorComponentFlags.GBit | ColorComponentFlags.BBit | ColorComponentFlags.ABit,
                BlendEnable = false,
                SrcColorBlendFactor = BlendFactor.One,
                DstColorBlendFactor = BlendFactor.Zero,
                ColorBlendOp = BlendOp.Add,
                SrcAlphaBlendFactor = BlendFactor.One,
                DstAlphaBlendFactor = BlendFactor.Zero,
                AlphaBlendOp = BlendOp.Add
            };

            PipelineColorBlendStateCreateInfo colorBlending = new PipelineColorBlendStateCreateInfo()
            {
                SType = StructureType.PipelineColorBlendStateCreateInfo,
                LogicOpEnable = false,
                LogicOp = LogicOp.Copy,
                AttachmentCount = 1,
                PAttachments = &colorBlendAttachment,
            };

            colorBlending.BlendConstants[0] = 0;
            colorBlending.BlendConstants[1] = 0;
            colorBlending.BlendConstants[2] = 0;
            colorBlending.BlendConstants[3] = 0;

            // Depth Test
            PipelineDepthStencilStateCreateInfo depthStencil = new()
            {
                SType = StructureType.PipelineDepthStencilStateCreateInfo,
                DepthTestEnable = true,
                DepthWriteEnable = true,
                DepthCompareOp = CompareOp.Less,
                DepthBoundsTestEnable = false,
                StencilTestEnable = false
            };

            // Graphics Pipeline
            GraphicsPipelineCreateInfo pipelineInfo = new GraphicsPipelineCreateInfo()
            {
                SType = StructureType.GraphicsPipelineCreateInfo,
                StageCount = 2,
                PStages = shaderStages,
                PVertexInputState = &vertexInputInfo,
                PInputAssemblyState = &inputAssembly,
                PViewportState = &viewportState,
                PRasterizationState = &rasterizer,
                PMultisampleState = &multisampling,
                PColorBlendState = &colorBlending,
                PDepthStencilState = &depthStencil,
                PDynamicState = &dynamicState,
                Layout = GraphicsPipeline.pipelineLayout,
                RenderPass = GraphicsPipeline.renderPass,
                Subpass = 0,
                BasePipelineHandle = default
            };

            if (VulkanManager.vk.CreateGraphicsPipelines(VulkanManager.device, default, 1, in pipelineInfo, null, out pointPipeline) != Result.Success)
                Helper.ThrowException("Failed to create Point Pipeline");
            Helper.WriteLog("Point Pipeline created successfully...");
            created = true;

            // -------------------- Clean up --------------------
            VulkanManager.vk.DestroyShaderModule(VulkanManager.device, fragShaderModule, null);
            VulkanManager.vk.DestroyShaderModule(VulkanManager.device, vertShaderModule, null);
            SilkMarshal.Free((nint)vertShaderStageInfo.PName);
            SilkMarshal.Free((nint)fragShaderStageInfo.PName);
        }

        // Gọi trong RecordCommandBuffer, ngay sau lệnh vẽ tam giác (skybox)
        public static void Record(CommandBuffer commandBuffer)
        {
            if (!created) return;

            var scene = Program.overworldScene;
            if (scene.pointCount <= 0) return;

            VulkanManager.vk.CmdBindPipeline(commandBuffer, PipelineBindPoint.Graphics, pointPipeline);
            VulkanManager.vk.CmdDraw(commandBuffer, scene.pointCount, 1, (uint)scene.totalSceneMesh.vertices.Count - scene.pointCount, 0);
        }

        // Gọi cạnh chỗ hủy graphicsPipeline (CleanUpSwapChain và CleanUpGraphicsPipeline)
        public static void DestroyPipeline()
        {
            if (!created) return;
            created = false;

            VulkanManager.vk.DestroyPipeline(VulkanManager.device, pointPipeline, null);
        }
    }
}
