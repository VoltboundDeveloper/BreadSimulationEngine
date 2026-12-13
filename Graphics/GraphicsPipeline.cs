using System.Runtime.CompilerServices;
using Silk.NET.Core.Native;
using Silk.NET.Maths;
using Silk.NET.Vulkan;

using BreadEngine.Vulkan;
using BreadEngine.Engine;

using Buffer = Silk.NET.Vulkan.Buffer;
using Semaphore = Silk.NET.Vulkan.Semaphore;

namespace BreadEngine.Graphics
{
    public static unsafe class GraphicsPipeline
    {
        // Graphics Pipeline
        public static RenderPass renderPass;
        public static PipelineLayout pipelineLayout;
        public static Pipeline graphicsPipeline;

        // Command Buffers and Frame Buffers (things that we need to draw something on screen)
        public static Framebuffer[] swapChainFramebuffers;
        public static CommandPool commandPool;
        public static CommandBuffer[]? commandBuffers;

        // Sync Objects
        public static Semaphore[] imageAvailableSemaphores;
        public static Semaphore[] renderFinishedSemaphores;
        public static Fence[] inFlightFences;
        private static Fence[] imagesInFlight;

        public static int currentFrame = 0;
        public static readonly int MAX_FRAMES_IN_FLIGHT = 2;

        // VBO and IBO
        public static VBO vbo;
        public static ulong vboSize;
        public static Buffer[] vertexBuffers;
        public static ulong[] offsets;

        public static IBO ibo;
        public static ulong iboSize;

        // UBO
        public static DescriptorSetLayout descriptorSetLayout;
        public static DescriptorPool descriptorPool;
        public static DescriptorSet[] descriptorSets;
        public static UBO[] ubos;

        // Depth Test
        public static Image depthImage;
        public static DeviceMemory depthImageMemory;
        public static ImageView depthImageView;

        public static void InitGraphicsPipeline()
        {
            Helper.WriteLog("Initializing Graphics Pipeline...");
            CreateRenderPass();
            CreateDescriptorSetLayout();
            CreateGraphicsPipeline();
            CreateDepthResources();
            CreateFramebuffers();
            CreateCommandPool();
            CreateBuffers();
            CreateCommandBuffers();
            CreateSyncObjects();
            CreateDescriptorPool();
            CreateDescriptorSets();
            PointGraphicsPipeline.CreatePipeline();
        }

        public static void CleanUpGraphicsPipeline()
        {
            Helper.WriteLog("Cleaning up Graphics Pipeline...");

            VulkanManager.vk.DeviceWaitIdle(VulkanManager.device);

            VulkanManager.vk.DestroyDescriptorPool(VulkanManager.device, descriptorPool, null);
            VulkanManager.vk.DestroyDescriptorSetLayout(VulkanManager.device, descriptorSetLayout, null);

            vbo.Dispose();
            ibo.Dispose();
            foreach (UBO ubo in ubos)
            {
                ubo.Dispose();
            }

            foreach (Framebuffer framebuffer in swapChainFramebuffers)
            {
                VulkanManager.vk.DestroyFramebuffer(VulkanManager.device, framebuffer, null);
            }

            for (int i = 0; i < MAX_FRAMES_IN_FLIGHT; i++)
            {
                VulkanManager.vk.DestroySemaphore(VulkanManager.device, imageAvailableSemaphores[i], null);
                VulkanManager.vk.DestroyFence(VulkanManager.device, inFlightFences[i], null);
            }

            for (int i = 0; i < renderFinishedSemaphores.Length; i++)
            {
                VulkanManager.vk.DestroySemaphore(VulkanManager.device, renderFinishedSemaphores[i], null);
            }

            VulkanManager.vk.DestroyCommandPool(VulkanManager.device, commandPool, null);

            VulkanManager.vk.DestroyImage(VulkanManager.device, depthImage, null);
            VulkanManager.vk.FreeMemory(VulkanManager.device, depthImageMemory, null);
            VulkanManager.vk.DestroyImageView(VulkanManager.device, depthImageView, null);

            VulkanManager.vk.DestroyPipeline(VulkanManager.device, graphicsPipeline, null);
            PointGraphicsPipeline.DestroyPipeline();
            VulkanManager.vk.DestroyPipelineLayout(VulkanManager.device, pipelineLayout, null);
            VulkanManager.vk.DestroyRenderPass(VulkanManager.device, renderPass, null);
        }

        public static void CreateRenderPass()
        {
            Helper.WriteLog("Creating Render Pass...");

            AttachmentDescription colorAttachment = new AttachmentDescription()
            {
                Format = VulkanManager.swapChainImageFormat,
                Samples = SampleCountFlags.Count1Bit,
                LoadOp = AttachmentLoadOp.Clear,
                StoreOp = AttachmentStoreOp.Store,
                StencilLoadOp = AttachmentLoadOp.DontCare,
                InitialLayout = ImageLayout.Undefined,
                FinalLayout = ImageLayout.PresentSrcKhr
            };

            AttachmentReference colorAttachmentRef = new AttachmentReference()
            {
                Attachment = 0,
                Layout = ImageLayout.ColorAttachmentOptimal
            };

            AttachmentDescription depthAttachment = new AttachmentDescription()
            {
                Format = FindDepthFormat(),
                Samples = SampleCountFlags.Count1Bit,
                LoadOp = AttachmentLoadOp.Clear,
                StoreOp = AttachmentStoreOp.DontCare,
                StencilLoadOp = AttachmentLoadOp.DontCare,
                StencilStoreOp = AttachmentStoreOp.DontCare,
                InitialLayout = ImageLayout.Undefined,
                FinalLayout = ImageLayout.DepthStencilAttachmentOptimal
            };

            AttachmentReference depthAttachmentRef = new AttachmentReference()
            {
                Attachment = 1,
                Layout = ImageLayout.DepthStencilAttachmentOptimal
            };

            SubpassDescription subpass = new SubpassDescription()
            {
                PipelineBindPoint = PipelineBindPoint.Graphics,
                ColorAttachmentCount = 1,
                PColorAttachments = &colorAttachmentRef,
                PDepthStencilAttachment = &depthAttachmentRef
            };

            SubpassDependency dependency = new SubpassDependency()
            {
                SrcSubpass = Vk.SubpassExternal,
                DstSubpass = 0,
                SrcStageMask = PipelineStageFlags.ColorAttachmentOutputBit | PipelineStageFlags.EarlyFragmentTestsBit,
                SrcAccessMask = 0,
                DstStageMask = PipelineStageFlags.ColorAttachmentOutputBit | PipelineStageFlags.EarlyFragmentTestsBit,
                DstAccessMask = AccessFlags.ColorAttachmentWriteBit | AccessFlags.DepthStencilAttachmentWriteBit
            };

            AttachmentDescription[] attachments = new AttachmentDescription[2] { colorAttachment, depthAttachment };

            fixed (AttachmentDescription* attachmentsPtr = attachments)
            {
                RenderPassCreateInfo renderPassInfo = new RenderPassCreateInfo()
                {
                    SType = StructureType.RenderPassCreateInfo,
                    AttachmentCount = (uint)attachments.Length,
                    PAttachments = attachmentsPtr,
                    SubpassCount = 1,
                    PSubpasses = &subpass,
                    DependencyCount = 1,
                    PDependencies = &dependency
                };

                if (VulkanManager.vk.CreateRenderPass(VulkanManager.device, in renderPassInfo, null, out renderPass) != Result.Success)
                    Helper.ThrowException("Failed to create Render Pass...");
            }

            Helper.WriteLog("Render Pass created successfully...");
        }

        public static void CreateGraphicsPipeline()
        {
            Helper.WriteLog("Creating Graphics Pipeline...");

            // -------------------- Shader --------------------
            byte[] vertShaderCode = File.ReadAllBytes("Shaders/Triangle/TriangleVertexShader.spv");
            byte[] fragShaderCode = File.ReadAllBytes("Shaders/Triangle/TriangleFragmentShader.spv");
            ShaderModule vertShaderModule = CreateShaderModule(vertShaderCode);
            ShaderModule fragShaderModule = CreateShaderModule(fragShaderCode);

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
                Topology = PrimitiveTopology.TriangleList,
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

            // Pipeline layout
            DescriptorSetLayout[] descriptorSetLayouts = new DescriptorSetLayout[] { descriptorSetLayout };

            PipelineLayoutCreateInfo pipelineLayoutInfo = new PipelineLayoutCreateInfo()
            {
                SType = StructureType.PipelineLayoutCreateInfo,
                SetLayoutCount = 1,
                PushConstantRangeCount = 0
            };

            fixed (DescriptorSetLayout* descriptorSetLayoutPtr = descriptorSetLayouts)
            {
                pipelineLayoutInfo.PSetLayouts = descriptorSetLayoutPtr;
            }

            if (VulkanManager.vk.CreatePipelineLayout(VulkanManager.device, in pipelineLayoutInfo, null, out pipelineLayout) != Result.Success)
                Helper.ThrowException("Failed to create Pipeline Layout...");
            Helper.WriteLog("Pipeline Layout created successfully...");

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
                Layout = pipelineLayout,
                RenderPass = renderPass,
                Subpass = 0,
                BasePipelineHandle = default
            };

            if (VulkanManager.vk.CreateGraphicsPipelines(VulkanManager.device, default, 1, in pipelineInfo, null, out graphicsPipeline) != Result.Success)
                Helper.ThrowException("Failed to create Graphics Pipeline");
            Helper.WriteLog("Graphics Pipeline created successfully...");

            // -------------------- Clean up --------------------
            VulkanManager.vk.DestroyShaderModule(VulkanManager.device, fragShaderModule, null);
            VulkanManager.vk.DestroyShaderModule(VulkanManager.device, vertShaderModule, null);
            SilkMarshal.Free((nint)vertShaderStageInfo.PName);
            SilkMarshal.Free((nint)fragShaderStageInfo.PName);
        }

        public static ShaderModule CreateShaderModule(byte[] code)
        {
            Helper.WriteLog("Creating Shader Module...");
            ShaderModuleCreateInfo createInfo = new ShaderModuleCreateInfo()
            {
                SType = StructureType.ShaderModuleCreateInfo,
                CodeSize = (nuint)code.Length
            };
            fixed (byte* codePtr = code)
            {
                createInfo.PCode = (uint*)codePtr;
            }
            ShaderModule shaderModule;
            if (VulkanManager.vk.CreateShaderModule(VulkanManager.device, in createInfo, null, out shaderModule) != Result.Success)
                Helper.ThrowException("Failed to create Shader Module...");
            Helper.WriteLog("Shader Module created successfully...");
            return shaderModule;
        }

        public static void CreateFramebuffers()
        {
            Helper.WriteLog("Creating Frame Buffers...");
            swapChainFramebuffers = new Framebuffer[VulkanManager.swapChainImageViews.Length];

            for (int i = 0; i < VulkanManager.swapChainImageViews.Length; i++)
            {
                var attachments = new[] { VulkanManager.swapChainImageViews[i], depthImageView };

                fixed (ImageView* attachmentsPtr = attachments)
                {
                    FramebufferCreateInfo framebufferInfo = new()
                    {
                        SType = StructureType.FramebufferCreateInfo,
                        RenderPass = renderPass,
                        AttachmentCount = (uint)attachments.Length,
                        PAttachments = attachmentsPtr,
                        Width = VulkanManager.swapChainExtent.Width,
                        Height = VulkanManager.swapChainExtent.Height,
                        Layers = 1,
                    };

                    if (VulkanManager.vk.CreateFramebuffer(VulkanManager.device, in framebufferInfo, null, out swapChainFramebuffers[i]) != Result.Success)
                        Helper.ThrowException("Failed to create Framebuffers...");
                }
            }

            Helper.WriteLog("Frame Buffers created successfully...");
        }

        public static void CreateCommandPool()
        {
            Helper.WriteLog("Creating Command Pool...");
            QueueFamilyIndices queueFamiliyIndicies = VulkanManager.FindQueueFamilies(VulkanManager.physicalDevice);
            CommandPoolCreateInfo poolInfo = new()
            {
                SType = StructureType.CommandPoolCreateInfo,
                QueueFamilyIndex = queueFamiliyIndicies.GraphicsFamily.Value,
                Flags = CommandPoolCreateFlags.ResetCommandBufferBit
            };

            if (VulkanManager.vk.CreateCommandPool(VulkanManager.device, in poolInfo, null, out commandPool) != Result.Success)
                Helper.ThrowException("Failed to create Command Pool...");
            Helper.WriteLog("Command Pool created successfully...");
        }

        public static void CreateBuffers()
        {
            void* data;

            // -------------------- VBO --------------------
            uint verticesCount = (uint)Program.overworldScene.totalSceneMesh.vertices.Count;
            uint indicesCount = (uint)Program.overworldScene.totalSceneMesh.indices.Count;
            
            
            vboSize = (ulong)(Unsafe.SizeOf<Vertex>() * verticesCount);
            vbo = new VBO(vboSize);

            VulkanManager.vk.MapMemory(VulkanManager.device, vbo.memory, 0, vboSize, 0, &data);
            Program.overworldScene.totalSceneMesh.vertices.ToArray().AsSpan().CopyTo(new Span<Vertex>(data, (int)verticesCount));
            VulkanManager.vk.UnmapMemory(VulkanManager.device, vbo.memory);

            vertexBuffers = new Buffer[] { vbo.buffer };
            offsets = new ulong[] { 0 };

            // -------------------- IBO --------------------
            iboSize = (ulong)(Unsafe.SizeOf<int>() * indicesCount);
            ibo = new IBO(iboSize);

            VulkanManager.vk.MapMemory(VulkanManager.device, ibo.memory, 0, iboSize, 0, &data);
            Program.overworldScene.totalSceneMesh.indices.ToArray().AsSpan().CopyTo(new Span<int>(data, (int)indicesCount));
            VulkanManager.vk.UnmapMemory(VulkanManager.device, ibo.memory);

            // -------------------- UBOs --------------------
            ulong uboSize = (ulong)Unsafe.SizeOf<UBOData>();
            ubos = new UBO[VulkanManager.swapChainImages.Length];
            for (int i = 0; i < VulkanManager.swapChainImages.Length; i++)
            {
                ubos[i] = new UBO(uboSize);
            }
        }

        public static void CreateCommandBuffers()
        {
            Helper.WriteLog("Allocating Command Buffers...");
            commandBuffers = new CommandBuffer[swapChainFramebuffers!.Length];

            CommandBufferAllocateInfo allocInfo = new()
            {
                SType = StructureType.CommandBufferAllocateInfo,
                CommandPool = commandPool,
                Level = CommandBufferLevel.Primary,
                CommandBufferCount = (uint)commandBuffers.Length,
            };

            fixed (CommandBuffer* commandBuffersPtr = commandBuffers)
            {
                if (VulkanManager.vk.AllocateCommandBuffers(VulkanManager.device, in allocInfo, commandBuffersPtr) != Result.Success)
                    Helper.ThrowException("Failed to allocate Command Buffers...");
            }
            Helper.WriteLog("Command Buffers allocated successfully...");
        }

        public static void RecordCommandBuffer(CommandBuffer commandBuffer, uint imageIndex)
        {
            CommandBufferBeginInfo beginInfo = new()
            {
                SType = StructureType.CommandBufferBeginInfo,
            };

            if (VulkanManager.vk.BeginCommandBuffer(commandBuffer, in beginInfo) != Result.Success)
                Helper.ThrowException("Failed to begin recording Command Buffer...");

            RenderPassBeginInfo renderPassInfo = new()
            {
                SType = StructureType.RenderPassBeginInfo,
                RenderPass = renderPass,
                Framebuffer = swapChainFramebuffers[imageIndex],
                RenderArea =
                {
                    Offset = { X = 0, Y = 0 },
                    Extent = VulkanManager.swapChainExtent,
                }
            };

            ClearValue[] clearValues = new ClearValue[2]
            {
                new ClearValue() { Color = new ClearColorValue() { Float32_0 = 0, Float32_1 = 0, Float32_2 = 0, Float32_3 = 1 } },
                new ClearValue() { DepthStencil = new ClearDepthStencilValue() { Depth = 1, Stencil = 0 } }
            };

            fixed (ClearValue* clearValuesPtr = clearValues)
            {
                renderPassInfo.ClearValueCount = (uint)clearValues.Length;
                renderPassInfo.PClearValues = clearValuesPtr;
            }

            VulkanManager.vk.CmdBeginRenderPass(commandBuffer, &renderPassInfo, SubpassContents.Inline);
            VulkanManager.vk.CmdBindPipeline(commandBuffer, PipelineBindPoint.Graphics, graphicsPipeline);

            Viewport viewport = new Viewport()
            {
                X = 0,
                Y = 0,
                Width = VulkanManager.swapChainExtent.Width,
                Height = VulkanManager.swapChainExtent.Height,
                MinDepth = 0,
                MaxDepth = 1
            };
            VulkanManager.vk.CmdSetViewport(commandBuffer, 0, 1, &viewport);

            Rect2D scissor = new Rect2D()
            {
                Offset = new Offset2D() { X = 0, Y = 0 },
                Extent = VulkanManager.swapChainExtent
            };
            VulkanManager.vk.CmdSetScissor(commandBuffer, 0, 1, &scissor);

            fixed (ulong* offsetsPtr = offsets)
            {
                fixed (Buffer* vertexBuffersPtr = vertexBuffers)
                {
                    VulkanManager.vk.CmdBindVertexBuffers(commandBuffer, 0, 1, vertexBuffersPtr, offsetsPtr);
                }
            }
            VulkanManager.vk.CmdBindIndexBuffer(commandBuffer, ibo.buffer, 0, IndexType.Uint32);

            fixed (DescriptorSet* descriptorSetsPtr = descriptorSets)
            {
                // FIX: Bind descriptor set theo currentFrame để khớp với UpdateUniformBuffer(currentFrame)
                VulkanManager.vk.CmdBindDescriptorSets(commandBuffer, PipelineBindPoint.Graphics, pipelineLayout, 0, 1, &descriptorSetsPtr[currentFrame], 0, null);
            }

            VulkanManager.vk.CmdDrawIndexed(commandBuffer, (uint)Program.overworldScene.totalSceneMesh.indices.Count, 1, 0, 0, 0);
            PointGraphicsPipeline.Record(commandBuffer);
            VulkanManager.vk.CmdEndRenderPass(commandBuffer);

            if (VulkanManager.vk.EndCommandBuffer(commandBuffer) != Result.Success) Helper.ThrowException("Failed to record Command Buffer...");
        }

        public static void CreateSyncObjects()
        {
            Helper.WriteLog("Creating Synchronization Objects for a Frame...");

            imageAvailableSemaphores = new Semaphore[MAX_FRAMES_IN_FLIGHT];
            renderFinishedSemaphores = new Semaphore[VulkanManager.swapChainImages.Length];
            inFlightFences = new Fence[MAX_FRAMES_IN_FLIGHT];
            imagesInFlight = new Fence[VulkanManager.swapChainImages.Length];

            SemaphoreCreateInfo semaphoreInfo = new SemaphoreCreateInfo()
            {
                SType = StructureType.SemaphoreCreateInfo
            };

            FenceCreateInfo fenceInfo = new FenceCreateInfo()
            {
                SType = StructureType.FenceCreateInfo,
                Flags = FenceCreateFlags.SignaledBit
            };

            for (int i = 0; i < MAX_FRAMES_IN_FLIGHT; i++)
            {
                if (VulkanManager.vk.CreateSemaphore(VulkanManager.device, in semaphoreInfo, null, out imageAvailableSemaphores[i]) != Result.Success ||
                    VulkanManager.vk.CreateFence(VulkanManager.device, in fenceInfo, null, out inFlightFences[i]) != Result.Success)
                    Helper.ThrowException("Failed to create Synchronization Objects for a Frame...");
            }

            for (int i = 0; i < renderFinishedSemaphores.Length; i++)
            {
                if (VulkanManager.vk.CreateSemaphore(VulkanManager.device, in semaphoreInfo, null, out renderFinishedSemaphores[i]) != Result.Success)
                    Helper.ThrowException("Failed to create Render Finished semaphore...");
            }

            Helper.WriteLog("Synchronization Objects for a Frame created successfully...");
        }

        public static void DrawFrame()
        {
            // Wait until the previous frame using this slot has finished
            VulkanManager.vk.WaitForFences(VulkanManager.device, 1, in inFlightFences![currentFrame], true, ulong.MaxValue);

            uint imageIndex = 0;
            Result acquireResult = VulkanManager.khrSwapChain.AcquireNextImage(VulkanManager.device, VulkanManager.swapChain, ulong.MaxValue,
                imageAvailableSemaphores![currentFrame], default, ref imageIndex);

            if (acquireResult == Result.ErrorOutOfDateKhr)
            {
                RecreateSwapChain();
                return;
            }
            else if (acquireResult != Result.Success && acquireResult != Result.SuboptimalKhr)
            {
                Helper.ThrowException("Failed to acquire Swap Chain Image...");
            }

            // Make sure the image is not still in use by a previous frame
            if (imagesInFlight[imageIndex].Handle != default)
                VulkanManager.vk.WaitForFences(VulkanManager.device, 1, in imagesInFlight[imageIndex], true, ulong.MaxValue);
            imagesInFlight[imageIndex] = inFlightFences[currentFrame];

            // ---------- Submit ----------
            Semaphore* waitSemaphores = stackalloc Semaphore[] { imageAvailableSemaphores[currentFrame] };
            PipelineStageFlags* waitStages = stackalloc PipelineStageFlags[] { PipelineStageFlags.ColorAttachmentOutputBit };
            CommandBuffer buffer = commandBuffers![imageIndex];

            Semaphore* signalSemaphores = stackalloc Semaphore[] { renderFinishedSemaphores[imageIndex] };

            UpdateMeshBuffers();
            // FIX: Cập nhật UBO theo currentFrame sau khi đã đợi inFlightFences[currentFrame]
            UpdateUniformBuffer(currentFrame);

            VulkanManager.vk.ResetFences(VulkanManager.device, 1, in inFlightFences[currentFrame]);
            VulkanManager.vk.ResetCommandBuffer(commandBuffers[imageIndex], 0);
            RecordCommandBuffer(commandBuffers[imageIndex], imageIndex);

            SubmitInfo submitInfo = new SubmitInfo()
            {
                SType = StructureType.SubmitInfo,
                WaitSemaphoreCount = 1,
                PWaitSemaphores = waitSemaphores,
                PWaitDstStageMask = waitStages,
                CommandBufferCount = 1,
                PCommandBuffers = &buffer,
                SignalSemaphoreCount = 1,
                PSignalSemaphores = signalSemaphores
            };

            if (VulkanManager.vk.QueueSubmit(VulkanManager.graphicsQueue, 1, in submitInfo, inFlightFences[currentFrame]) != Result.Success)
                Helper.ThrowException("Failed to submit draw Command Buffer...");

            // ---------- Present ----------
            SwapchainKHR* swapChains = stackalloc SwapchainKHR[] { VulkanManager.swapChain };

            PresentInfoKHR presentInfo = new PresentInfoKHR()
            {
                SType = StructureType.PresentInfoKhr,
                WaitSemaphoreCount = 1,
                PWaitSemaphores = signalSemaphores,
                SwapchainCount = 1,
                PSwapchains = swapChains,
                PImageIndices = &imageIndex
            };

            Result presentResult = VulkanManager.khrSwapChain.QueuePresent(VulkanManager.presentQueue, in presentInfo);
            if (acquireResult == Result.SuboptimalKhr || presentResult == Result.ErrorOutOfDateKhr || presentResult == Result.SuboptimalKhr)
            {
                RecreateSwapChain();
            }

            currentFrame = (currentFrame + 1) % MAX_FRAMES_IN_FLIGHT;
        }

        private static void RecreateSwapChain()
        {
            Helper.WriteLog("Detected a Swap Chain change, reacreating Swap Chain...");
            Vector2D<int> framebufferSize = Program.window.FramebufferSize;

            while (framebufferSize.X == 0 || framebufferSize.Y == 0)
            {
                framebufferSize = Program.window.FramebufferSize;
                Program.window.DoEvents();
            }

            VulkanManager.vk.DeviceWaitIdle(VulkanManager.device);

            CleanUpSwapChain();

            VulkanManager.CreateSwapChain();
            VulkanManager.CreateImageViews();
            CreateRenderPass();
            CreateGraphicsPipeline();
            CreateDepthResources();
            CreateFramebuffers();
            CreateCommandBuffers();
            PointGraphicsPipeline.CreatePipeline();

            imagesInFlight = new Fence[VulkanManager.swapChainImages.Length];
            Helper.WriteLog("Swap Chain recreated successfully...");
        }

        public static void CleanUpSwapChain()
        {
            foreach (var framebuffer in swapChainFramebuffers!)
            {
                VulkanManager.vk.DestroyFramebuffer(VulkanManager.device, framebuffer, null);
            }

            fixed (CommandBuffer* commandBuffersPtr = commandBuffers)
            {
                VulkanManager.vk.FreeCommandBuffers(VulkanManager.device, commandPool, (uint)commandBuffers.Length, commandBuffersPtr);
            }

            VulkanManager.vk.DestroyPipeline(VulkanManager.device, graphicsPipeline, null);
            PointGraphicsPipeline.DestroyPipeline();
            VulkanManager.vk.DestroyPipelineLayout(VulkanManager.device, pipelineLayout, null);
            VulkanManager.vk.DestroyRenderPass(VulkanManager.device, renderPass, null);

            foreach (ImageView imageView in VulkanManager.swapChainImageViews!)
            {
                VulkanManager.vk.DestroyImageView(VulkanManager.device, imageView, null);
            }

            VulkanManager.khrSwapChain.DestroySwapchain(VulkanManager.device, VulkanManager.swapChain, null);
        }

        public static void CreateDescriptorSetLayout()
        {
            Helper.WriteLog("Creating Descriptor Set layout...");

            DescriptorSetLayoutBinding uboLayoutBinding = new()
            {
                Binding = 0,
                DescriptorCount = 1,
                DescriptorType = DescriptorType.UniformBuffer,
                PImmutableSamplers = null,
                StageFlags = ShaderStageFlags.VertexBit
            };

            DescriptorSetLayoutCreateInfo layoutInfo = new()
            {
                SType = StructureType.DescriptorSetLayoutCreateInfo,
                BindingCount = 1,
                PBindings = &uboLayoutBinding
            };

            if (VulkanManager.vk.CreateDescriptorSetLayout(VulkanManager.device, in layoutInfo, null, out descriptorSetLayout) != Result.Success)
                Helper.ThrowException("Failed to create Descriptor Set layout...");

            Helper.WriteLog("Descriptor Set layout created successfully...");
        }

        public static void UpdateMeshBuffers()
        {
            if (Program.overworldScene.totalSceneMesh.vertices.Count == 0 || Program.overworldScene.totalSceneMesh.indices.Count == 0)
                return;

            void* data;

            // ---------- VBO ----------
            ulong newVboSize = (ulong)(Unsafe.SizeOf<Vertex>() * Program.overworldScene.totalSceneMesh.vertices.Count);

            if (newVboSize > vboSize)
            {
                // FIX: Đợi GPU rảnh, giải phóng VBO cũ và cập nhật vertexBuffers[0]
                VulkanManager.vk.DeviceWaitIdle(VulkanManager.device);
                vbo.Dispose();
                vbo = new VBO(newVboSize);
                vboSize = newVboSize;
                vertexBuffers[0] = vbo.buffer;
            }

            var verticesArray = Program.overworldScene.totalSceneMesh.vertices.ToArray();
            VulkanManager.vk.MapMemory(VulkanManager.device, vbo.memory, 0, newVboSize, 0, &data);
            verticesArray.AsSpan().CopyTo(new Span<Vertex>(data, verticesArray.Length));
            VulkanManager.vk.UnmapMemory(VulkanManager.device, vbo.memory);

            // ---------- IBO ----------
            ulong newIboSize = (ulong)(Unsafe.SizeOf<int>() * Program.overworldScene.totalSceneMesh.indices.Count);

            if (newIboSize > iboSize)
            {
                // FIX: Đợi GPU rảnh trước khi giải phóng và tạo lại IBO
                VulkanManager.vk.DeviceWaitIdle(VulkanManager.device);
                ibo.Dispose();
                ibo = new IBO(newIboSize);
                iboSize = newIboSize;
            }

            var indicesArray = Program.overworldScene.totalSceneMesh.indices.ToArray();
            VulkanManager.vk.MapMemory(VulkanManager.device, ibo.memory, 0, newIboSize, 0, &data);
            indicesArray.AsSpan().CopyTo(new Span<int>(data, indicesArray.Length));
            VulkanManager.vk.UnmapMemory(VulkanManager.device, ibo.memory);
        }

        public static void UpdateUniformBuffer(int currentImage)
        {
            void* data;
            VulkanManager.vk.MapMemory(VulkanManager.device, ubos[currentImage].memory, 0, (ulong)Unsafe.SizeOf<UBOData>(), 0, &data);
            new Span<UBOData>(data, 1)[0] = Program.overworldScene.uboData;
            VulkanManager.vk.UnmapMemory(VulkanManager.device, ubos[currentImage].memory);
        }

        public static uint FindMemoryType(uint typeFilter, MemoryPropertyFlags properties)
        {
            VulkanManager.vk.GetPhysicalDeviceMemoryProperties(VulkanManager.physicalDevice, out PhysicalDeviceMemoryProperties memProperties);

            for (uint i = 0; i < memProperties.MemoryTypeCount; i++)
            {
                if ((typeFilter & (1u << (int)i)) != 0 &&
                    (memProperties.MemoryTypes[(int)i].PropertyFlags & properties) == properties)
                {
                    return i;
                }
            }

            Helper.ThrowException("Failed to find suitable memory type...");
            return 0;
        }

        public static void CreateDescriptorPool()
        {
            Helper.WriteLog("Creating Descriptor Pool...");
            DescriptorPoolSize poolSize = new DescriptorPoolSize()
            {
                Type = DescriptorType.UniformBuffer,
                DescriptorCount = (uint)VulkanManager.swapChainImages.Length,
            };

            DescriptorPoolCreateInfo poolInfo = new DescriptorPoolCreateInfo()
            {
                SType = StructureType.DescriptorPoolCreateInfo,
                PoolSizeCount = 1,
                PPoolSizes = &poolSize,
                MaxSets = (uint)VulkanManager.swapChainImages.Length,
            };

            fixed (DescriptorPool* descriptorPoolPtr = &descriptorPool)
            {
                if (VulkanManager.vk.CreateDescriptorPool(VulkanManager.device, in poolInfo, null, descriptorPoolPtr) != Result.Success)
                    Helper.ThrowException("Failed to create Descriptor Pool...");
            }
            Helper.WriteLog("Descriptor Pool created successfully...");
        }

        public static void CreateDescriptorSets()
        {
            Helper.WriteLog("Allocating Descriptor Sets...");
            DescriptorSetLayout[] layouts = new DescriptorSetLayout[VulkanManager.swapChainImages.Length];
            Array.Fill(layouts, descriptorSetLayout);

            fixed (DescriptorSetLayout* layoutsPtr = layouts)
            {
                DescriptorSetAllocateInfo allocateInfo = new()
                {
                    SType = StructureType.DescriptorSetAllocateInfo,
                    DescriptorPool = descriptorPool,
                    DescriptorSetCount = (uint)VulkanManager.swapChainImages.Length,
                    PSetLayouts = layoutsPtr,
                };

                descriptorSets = new DescriptorSet[VulkanManager.swapChainImages.Length];
                fixed (DescriptorSet* descriptorSetsPtr = descriptorSets)
                {
                    if (VulkanManager.vk.AllocateDescriptorSets(VulkanManager.device, in allocateInfo, descriptorSetsPtr) != Result.Success)
                        Helper.ThrowException("Failed to allocate Descriptor Sets...");
                }
            }

            // FIX: Cập nhật đủ cho toàn bộ swapChainImages.Length thay vì chỉ MAX_FRAMES_IN_FLIGHT
            for (int i = 0; i < VulkanManager.swapChainImages.Length; i++)
            {
                DescriptorBufferInfo bufferInfo = new DescriptorBufferInfo()
                {
                    Buffer = ubos[i].buffer,
                    Offset = 0,
                    Range = (ulong)Unsafe.SizeOf<UBOData>()
                };

                WriteDescriptorSet descriptorWrite = new WriteDescriptorSet()
                {
                    SType = StructureType.WriteDescriptorSet,
                    DstSet = descriptorSets[i],
                    DstBinding = 0,
                    DstArrayElement = 0,
                    DescriptorType = DescriptorType.UniformBuffer,
                    DescriptorCount = 1,
                    PBufferInfo = &bufferInfo
                };

                VulkanManager.vk.UpdateDescriptorSets(VulkanManager.device, 1, &descriptorWrite, 0, null);
            }
            Helper.WriteLog("Descriptor Sets allocated successfully...");
        }

        public static void CreateDepthResources()
        {
            Format depthFormat = FindDepthFormat();
            CreateImage(VulkanManager.swapChainExtent.Width, VulkanManager.swapChainExtent.Height, depthFormat, ImageTiling.Optimal,
                ImageUsageFlags.DepthStencilAttachmentBit, MemoryPropertyFlags.DeviceLocalBit, ref depthImage, ref depthImageMemory);
            depthImageView = CreateImageView(depthImage, depthFormat, ImageAspectFlags.DepthBit);
        }

        public static Format FindSupportedFormat(IEnumerable<Format> candidates, ImageTiling tiling, FormatFeatureFlags features)
        {
            foreach (Format format in candidates)
            {
                VulkanManager.vk.GetPhysicalDeviceFormatProperties(VulkanManager.physicalDevice, format, out FormatProperties props);
                if (tiling == ImageTiling.Linear && (props.LinearTilingFeatures & features) == features) return format;
                else if (tiling == ImageTiling.Optimal && (props.OptimalTilingFeatures & features) == features) return format;
            }

            Helper.ThrowException("Failed to find supported format...");
            return default;
        }

        public static Format FindDepthFormat()
        {
            return FindSupportedFormat(new Format[] { Format.D32Sfloat, Format.D32SfloatS8Uint, Format.D24UnormS8Uint },
                ImageTiling.Optimal, FormatFeatureFlags.DepthStencilAttachmentBit);
        }

        public static void CreateImage(uint width, uint height, Format format, ImageTiling tiling, ImageUsageFlags usage,
            MemoryPropertyFlags properties, ref Image image, ref DeviceMemory imageMemory)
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
                MemoryTypeIndex = FindMemoryType(memRequirements.MemoryTypeBits, properties),
            };

            fixed (DeviceMemory* imageMemoryPtr = &imageMemory)
            {
                if (VulkanManager.vk.AllocateMemory(VulkanManager.device, in allocInfo, null, imageMemoryPtr) != Result.Success)
                    Helper.ThrowException("Failed to allocate Image Memory!");
            }

            VulkanManager.vk.BindImageMemory(VulkanManager.device, image, imageMemory, 0);
        }

        public static ImageView CreateImageView(Image image, Format format, ImageAspectFlags aspectFlags)
        {
            ImageViewCreateInfo createInfo = new()
            {
                SType = StructureType.ImageViewCreateInfo,
                Image = image,
                ViewType = ImageViewType.Type2D,
                Format = format,
                SubresourceRange =
                {
                    AspectMask = aspectFlags,
                    BaseMipLevel = 0,
                    LevelCount = 1,
                    BaseArrayLayer = 0,
                    LayerCount = 1,
                }
            };

            if (VulkanManager.vk.CreateImageView(VulkanManager.device, in createInfo, null, out ImageView imageView) != Result.Success)
                Helper.ThrowException("Failed to create Image View...");

            return imageView;
        }
    }
}
