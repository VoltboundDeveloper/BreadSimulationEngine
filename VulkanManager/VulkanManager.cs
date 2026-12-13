using System.Runtime.CompilerServices;
using Silk.NET.Core;
using Silk.NET.Core.Native;
using Silk.NET.Maths;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.EXT;
using Silk.NET.Vulkan.Extensions.KHR;

namespace BreadEngine.Vulkan
{
    public static unsafe class VulkanManager
    {
        // Vulkan API and Vulkan Instance
        public static Vk vk;
        public static Instance vkInstance;

        // Validation Layer
        public static ExtDebugUtils debugUtils;
        public static DebugUtilsMessengerEXT debugMessenger;
        public static readonly string[] validationLayers = new string[] { "VK_LAYER_KHRONOS_validation" };

        // Physical Devices and Queue Families
        public static PhysicalDevice physicalDevice;
        public static readonly Dictionary<PhysicalDeviceType, double> gpuScore = new Dictionary<PhysicalDeviceType, double>
        {
            {PhysicalDeviceType.DiscreteGpu, 1000},
            {PhysicalDeviceType.IntegratedGpu, 750},
            {PhysicalDeviceType.VirtualGpu, 500},
            {PhysicalDeviceType.Cpu, 250}
        };

        public static Device device;
        public static readonly string[] deviceExtensions = new string[] { KhrSwapchain.ExtensionName };
        public static Queue graphicsQueue;
        public static Queue presentQueue;

        // Window Surface
        public static KhrSurface khrSurface;
        public static SurfaceKHR surface;

        // Swap Chain
        public static KhrSwapchain khrSwapChain;
        public static SwapchainKHR swapChain;
        public static Image[] swapChainImages;
        public static Format swapChainImageFormat;
        public static Extent2D swapChainExtent;
        public static ImageView[] swapChainImageViews;

        public static void InitVulkan()
        {
            Helper.WriteLog("Initializing Vulkan...");
            if (Program.window.VkSurface == null) Helper.ThrowException("Windowing platform doesn't support Vulkan...");
            CreateInstance();
            SetupDebugMessenger();
            CreateSurface();
            PickPhysicalDevice();
            CreateLogicalDevice();
            CreateSwapChain();
            CreateImageViews();
        }

        public static void CleanUpVulkan()
        {
            Helper.WriteLog("Cleaning up Vulkan..." );
            debugUtils.DestroyDebugUtilsMessenger(vkInstance, debugMessenger, null);
            foreach (ImageView imageView in swapChainImageViews)
            {
                vk.DestroyImageView(device, imageView, null);
            }
            khrSwapChain.DestroySwapchain(device, swapChain, null);
            khrSurface.DestroySurface(vkInstance, surface, null);
            vk.DestroyDevice(device, null);
            vk.DestroyInstance(vkInstance, null);
            vk.Dispose();
        }

        public static void CreateInstance()
        {
            Helper.WriteLog("Creating Vulkan Instance...");
            vk = Vk.GetApi();

            Helper.WriteLog("Checking for Validation Layers support...");
            if (!CheckValidationLayerSupport()) Helper.ThrowException("Validation Layers requested but not available...");
            Helper.WriteLog("Validation Layers supported...");

            ApplicationInfo appInfo = new()
            {
                SType = StructureType.ApplicationInfo,
                PApplicationName = (byte*)SilkMarshal.StringToPtr("Chaos Craft"),
                ApplicationVersion = new Version32(1, 0, 0),
                PEngineName = (byte*)SilkMarshal.StringToPtr("Bread Engine"),
                EngineVersion = new Version32(1, 0, 0),
                ApiVersion = Vk.Version13
            };

            InstanceCreateInfo createInfo = new()
            {
                SType = StructureType.InstanceCreateInfo,
                PApplicationInfo = &appInfo
            };

            var glfwExtensions = GetRequiredExtensions();
            createInfo.EnabledExtensionCount = (uint)glfwExtensions.Length;
            createInfo.PpEnabledExtensionNames = (byte**)SilkMarshal.StringArrayToPtr(glfwExtensions);

            createInfo.EnabledLayerCount = (uint)validationLayers.Length;
            createInfo.PpEnabledLayerNames = (byte**)SilkMarshal.StringArrayToPtr(validationLayers);
            DebugUtilsMessengerCreateInfoEXT debugCreateInfo = new DebugUtilsMessengerCreateInfoEXT();
            PopulateDebugMessengerCreateInfo(ref debugCreateInfo);
            createInfo.PNext = &debugCreateInfo;

            if (vk.CreateInstance(in createInfo, null, out vkInstance) != Result.Success) Helper.ThrowException("Failed to create Vulkan Instance...");

            SilkMarshal.FreeString((IntPtr)appInfo.PApplicationName);
            SilkMarshal.FreeString((IntPtr)appInfo.PEngineName);

            SilkMarshal.FreeString((IntPtr)createInfo.PpEnabledExtensionNames);
            SilkMarshal.FreeString((IntPtr)createInfo.PpEnabledLayerNames);

            Helper.WriteLog("Vulkan Instance created successfully...");
        }

        public static string[] GetRequiredExtensions()
        {
            var glfwExtensions = Program.window.VkSurface.GetRequiredExtensions(out var glfwExtensionCount);
            var extensions = SilkMarshal.PtrToStringArray((nint)glfwExtensions, (int)glfwExtensionCount);
            return extensions.Append(ExtDebugUtils.ExtensionName).ToArray();
        }

        public static bool CheckValidationLayerSupport()
        {
            uint layerCount = 0;
            vk.EnumerateInstanceLayerProperties(ref layerCount, null);
            LayerProperties[] availableLayers = new LayerProperties[layerCount];
            fixed (LayerProperties* availableLayersPtr = availableLayers)
            {
                vk.EnumerateInstanceLayerProperties(ref layerCount, availableLayersPtr);
            }
            var availableLayerNames = availableLayers.Select(layer => SilkMarshal.PtrToString((IntPtr)layer.LayerName)).ToHashSet();
            return validationLayers.All(availableLayerNames.Contains);
        }

        public static void SetupDebugMessenger()
        {
            Helper.WriteLog("Setting up Debug Messenger...");
            vk.TryGetInstanceExtension(vkInstance, out debugUtils);
            DebugUtilsMessengerCreateInfoEXT createInfo = new DebugUtilsMessengerCreateInfoEXT();
            PopulateDebugMessengerCreateInfo(ref createInfo);
            if (debugUtils!.CreateDebugUtilsMessenger(vkInstance, in createInfo, null, out debugMessenger) != Result.Success)
                Helper.ThrowException("Failed to set up Debug Messenger...");
            Helper.WriteLog("Debug Messenger set up successfully...");
        }

        public static void PopulateDebugMessengerCreateInfo(ref DebugUtilsMessengerCreateInfoEXT createInfo)
        {
            createInfo.SType = StructureType.DebugUtilsMessengerCreateInfoExt;

            createInfo.MessageSeverity = DebugUtilsMessageSeverityFlagsEXT.VerboseBitExt |
                DebugUtilsMessageSeverityFlagsEXT.WarningBitExt |
                DebugUtilsMessageSeverityFlagsEXT.ErrorBitExt;

            createInfo.MessageType = DebugUtilsMessageTypeFlagsEXT.GeneralBitExt |
                DebugUtilsMessageTypeFlagsEXT.ValidationBitExt |
                DebugUtilsMessageTypeFlagsEXT.PerformanceBitExt;
            
            createInfo.PfnUserCallback = (DebugUtilsMessengerCallbackFunctionEXT)DebugCallback;
            createInfo.PUserData = null;
        }

        public static uint DebugCallback(DebugUtilsMessageSeverityFlagsEXT messageSeverity,
            DebugUtilsMessageTypeFlagsEXT messageType, DebugUtilsMessengerCallbackDataEXT* pCallbackData, void* pUserData)
        {
            if (messageSeverity >= DebugUtilsMessageSeverityFlagsEXT.WarningBitExt && messageSeverity < DebugUtilsMessageSeverityFlagsEXT.ErrorBitExt)
            {
                Helper.WriteLog(
                    $"Validation Layer warning callback: {SilkMarshal.PtrToString((nint)pCallbackData->PMessage)}",
                    ConsoleColor.Yellow
                );
            }
            else if (messageSeverity >= DebugUtilsMessageSeverityFlagsEXT.ErrorBitExt)
            {
                Helper.WriteLog(
                    $"Validation Layer error callback: {SilkMarshal.PtrToString((nint)pCallbackData->PMessage)}",
                    ConsoleColor.Red
                );
            }
            return Vk.False;
        }

        public static void PickPhysicalDevice()
        {
            Helper.WriteLog("Choosing a GPU...");
            List<PhysicalDevice> devices = vk.GetPhysicalDevices(vkInstance).ToList();
            if (devices.Count == 0) Helper.ThrowException("Failed to find a Vulkan-supported GPU on your machine...");
            double maxScore = double.MinValue;
            foreach (PhysicalDevice device in devices)
            {
                vk.GetPhysicalDeviceProperties(device, out PhysicalDeviceProperties deviceProperties);
                double deviceScore = gpuScore[deviceProperties.DeviceType] +
                    (double)deviceProperties.Limits.MaxImageDimension2D +
                    (double)deviceProperties.Limits.MaxSamplerAnisotropy +
                    (double)deviceProperties.Limits.MaxFramebufferWidth +
                    (double)deviceProperties.Limits.MaxFramebufferHeight +
                    (double)deviceProperties.Limits.MaxComputeWorkGroupInvocations +
                    (double)deviceProperties.Limits.MaxComputeSharedMemorySize;
                bool suitable = IsDeviceSuitable(device);
                if (deviceScore > maxScore && suitable)
                {
                    maxScore = deviceScore;
                    physicalDevice = device;
                }
                Helper.WriteLog($"{SilkMarshal.PtrToString((nint)deviceProperties.DeviceName)}, Score: {deviceScore}, Suitable: {Helper.BoolToString(suitable)}");
            }
            vk.GetPhysicalDeviceProperties(physicalDevice, out PhysicalDeviceProperties choosingDeviceProperties);
            Helper.WriteLog($"Choosing GPU: {SilkMarshal.PtrToString((nint)choosingDeviceProperties.DeviceName)}");
        }

        public static bool IsDeviceSuitable(PhysicalDevice device)
        {
            QueueFamilyIndices indices = FindQueueFamilies(device);
            vk.GetPhysicalDeviceFeatures(device, out PhysicalDeviceFeatures deviceFeatures);

            bool extensionsSupported = CheckDeviceExtensionsSupport(device);
            bool swapChainAdequate = false;
            if (CheckDeviceExtensionsSupport(device))
            {
                SwapChainSupportDetails swapChainSupport = QuerySwapChainSupport(device);
                swapChainAdequate = !(swapChainSupport.Formats.Length == 0) && !(swapChainSupport.PresentModes.Length == 0);
            }

            return indices.IsCompleted() && extensionsSupported && swapChainAdequate && deviceFeatures.SamplerAnisotropy && deviceFeatures.MultiDrawIndirect;
        }

        public static bool CheckDeviceExtensionsSupport(PhysicalDevice device)
        {
            uint extentionsCount = 0;
            vk.EnumerateDeviceExtensionProperties(device, (byte*)null, ref extentionsCount, null);
            ExtensionProperties[] availableExtensions = new ExtensionProperties[extentionsCount];
            fixed (ExtensionProperties* availableExtensionsPtr = availableExtensions)
            {
                vk.EnumerateDeviceExtensionProperties(device, (byte*)null, ref extentionsCount, availableExtensionsPtr);
            }
            HashSet<string?> availableExtensionNames = availableExtensions.Select(extension => SilkMarshal.PtrToString((nint)extension.ExtensionName)).ToHashSet();
            return deviceExtensions.All(availableExtensionNames.Contains);
        }

        public static QueueFamilyIndices FindQueueFamilies(PhysicalDevice device)
        {
            QueueFamilyIndices indices = new QueueFamilyIndices();
            uint queueFamilyCount = 0;
            vk.GetPhysicalDeviceQueueFamilyProperties(device, &queueFamilyCount, null);
            QueueFamilyProperties[] queueFamilies = new QueueFamilyProperties[queueFamilyCount];
            fixed (QueueFamilyProperties* queueFamiliesPtr = queueFamilies)
            {
                vk.GetPhysicalDeviceQueueFamilyProperties(device, &queueFamilyCount, queueFamiliesPtr);
            }
            uint i = 0;
            foreach (QueueFamilyProperties queueFamily in queueFamilies)
            {
                if (queueFamily.QueueFlags.HasFlag(QueueFlags.GraphicsBit)) indices.GraphicsFamily = i;
                else if (queueFamily.QueueFlags.HasFlag(QueueFlags.ComputeBit)) indices.ComputeFamily = i;

                khrSurface.GetPhysicalDeviceSurfaceSupport(device, i, surface, out Bool32 presentSupport);
                if (presentSupport) indices.PresentFamily = i;

                i++;
            }
            return indices;
        }

        public static void CreateLogicalDevice()
        {
            Helper.WriteLog("Creating Logical Device..." );
            QueueFamilyIndices indices = FindQueueFamilies(physicalDevice);

            var uniqueQueueFamilies = new[] { indices.GraphicsFamily!.Value, indices.PresentFamily!.Value };
            uniqueQueueFamilies = uniqueQueueFamilies.Distinct().ToArray();

            using GlobalMemory mem = GlobalMemory.Allocate(uniqueQueueFamilies.Length * Unsafe.SizeOf<DeviceQueueCreateInfo>());
            DeviceQueueCreateInfo* queueCreateInfos = (DeviceQueueCreateInfo*)Unsafe.AsPointer(ref mem.GetPinnableReference());

            float queuePriority = 1.0f;
            for (int i = 0; i < uniqueQueueFamilies.Length; i++)
            {
                queueCreateInfos[i] = new DeviceQueueCreateInfo()
                {
                    SType = StructureType.DeviceQueueCreateInfo,
                    QueueFamilyIndex = uniqueQueueFamilies[i],
                    QueueCount = 1,
                    PQueuePriorities = &queuePriority
                };
            }

            PhysicalDeviceFeatures deviceFeatures = new PhysicalDeviceFeatures();
            DeviceCreateInfo createInfo = new DeviceCreateInfo
            {
                SType = StructureType.DeviceCreateInfo,
                QueueCreateInfoCount = (uint)uniqueQueueFamilies.Length,
                PQueueCreateInfos = queueCreateInfos,
                PEnabledFeatures = &deviceFeatures,
                EnabledExtensionCount = (uint)deviceExtensions.Length,
                PpEnabledExtensionNames = (byte**)SilkMarshal.StringArrayToPtr(deviceExtensions)
            };
            if (vk.CreateDevice(physicalDevice, in createInfo, null, out device) != Result.Success)
                Helper.ThrowException("Failed to create Logical Device...");
            vk.GetDeviceQueue(device, indices.GraphicsFamily.Value, 0, out graphicsQueue);
            vk.GetDeviceQueue(device, indices.PresentFamily.Value, 0, out presentQueue);
            Helper.WriteLog("Logical Device created successfully...");
        }

        public static void CreateSurface()
        {
            Helper.WriteLog("Creating Window Surface...");
            if (!vk.TryGetInstanceExtension<KhrSurface>(vkInstance, out khrSurface)) Helper.ThrowException("Can't create Window Surface: KHR_surface extension not found...");
            surface = Program.window.VkSurface.Create<AllocationCallbacks>(vkInstance.ToHandle(), null).ToSurface();
            Helper.WriteLog("Window Surface created successfully...");
        }

        public static SwapChainSupportDetails QuerySwapChainSupport(PhysicalDevice device)
        {
            SwapChainSupportDetails details = new SwapChainSupportDetails();
            khrSurface.GetPhysicalDeviceSurfaceCapabilities(device, surface, out details.Capabilities);

            uint formatCount = 0;
            khrSurface.GetPhysicalDeviceSurfaceFormats(device, surface, ref formatCount, null);
            if (formatCount != 0)
            {
                details.Formats = new SurfaceFormatKHR[formatCount];
                fixed (SurfaceFormatKHR* FormatsPtr = details.Formats)
                {
                    khrSurface.GetPhysicalDeviceSurfaceFormats(device, surface, ref formatCount, FormatsPtr);
                }
            }
            else details.Formats = Array.Empty<SurfaceFormatKHR>();

            uint presentModeCount = 0;
            khrSurface.GetPhysicalDeviceSurfacePresentModes(device, surface, ref presentModeCount, null);
            if (presentModeCount != 0)
            {
                details.PresentModes = new PresentModeKHR[presentModeCount];
                fixed (PresentModeKHR* FormatsPtr = details.PresentModes)
                {
                    khrSurface.GetPhysicalDeviceSurfacePresentModes(device, surface, ref presentModeCount, FormatsPtr);
                }

            }
            else details.PresentModes = Array.Empty<PresentModeKHR>();

            return details;
        }

        public static SurfaceFormatKHR ChooseSwapSurfaceFormat(IReadOnlyList<SurfaceFormatKHR> availableFormats)
        {
            foreach (SurfaceFormatKHR availableFormat in availableFormats)
            {
                if (availableFormat.Format == Format.B8G8R8A8Srgb && availableFormat.ColorSpace == ColorSpaceKHR.SpaceSrgbNonlinearKhr) return availableFormat;
            }
            return availableFormats[0];
        }

        public static PresentModeKHR ChooseSwapPresentMode(IReadOnlyList<PresentModeKHR> availablePresentModes)
        {
            foreach (PresentModeKHR availablePresentMode in availablePresentModes)
            {
                if (availablePresentMode == PresentModeKHR.MailboxKhr) return availablePresentMode;
            }
            return PresentModeKHR.FifoKhr;
        }

        public static Extent2D ChooseSwapExtent(SurfaceCapabilitiesKHR Capabilities)
        {
            if (Capabilities.CurrentExtent.Width != uint.MaxValue) return Capabilities.CurrentExtent;
            else
            {
                Vector2D<int> framebufferSize = Program.window.FramebufferSize;
                Extent2D actualExtent = new()
                {
                    Width = (uint)framebufferSize.X,
                    Height = (uint)framebufferSize.Y
                };
                actualExtent.Width = Math.Clamp(actualExtent.Width, Capabilities.MinImageExtent.Width, Capabilities.MaxImageExtent.Width);
                actualExtent.Height = Math.Clamp(actualExtent.Height, Capabilities.MinImageExtent.Height, Capabilities.MaxImageExtent.Height);
                return actualExtent;
            }
        }

        public static void CreateSwapChain()
        {
            Helper.WriteLog("Creating Swap Chain...");
            SwapChainSupportDetails swapChainSupport = QuerySwapChainSupport(physicalDevice);
            SurfaceFormatKHR surfaceFormat = ChooseSwapSurfaceFormat(swapChainSupport.Formats);
            PresentModeKHR presentMode = ChooseSwapPresentMode(swapChainSupport.PresentModes);
            Extent2D extent = ChooseSwapExtent(swapChainSupport.Capabilities);

            uint imageCount = swapChainSupport.Capabilities.MinImageCount + 1;
            if (swapChainSupport.Capabilities.MaxImageCount > 0 && imageCount > swapChainSupport.Capabilities.MaxImageCount)
                imageCount = swapChainSupport.Capabilities.MaxImageCount;
            SwapchainCreateInfoKHR createInfo = new SwapchainCreateInfoKHR()
            {
                SType = StructureType.SwapchainCreateInfoKhr,
                Surface = surface,
                MinImageCount = imageCount,
                ImageFormat = surfaceFormat.Format,
                ImageColorSpace = surfaceFormat.ColorSpace,
                ImageExtent = extent,
                ImageArrayLayers = 1,
                ImageUsage = ImageUsageFlags.ColorAttachmentBit,
                PreTransform = swapChainSupport.Capabilities.CurrentTransform,
                CompositeAlpha = CompositeAlphaFlagsKHR.OpaqueBitKhr,
                PresentMode = presentMode,
                Clipped = true,
                OldSwapchain = default
            };

            QueueFamilyIndices indices = FindQueueFamilies(physicalDevice);
            uint* queueFamilyIndices = stackalloc uint[] { indices.GraphicsFamily!.Value, indices.PresentFamily!.Value };
            if (indices.GraphicsFamily != indices.PresentFamily)
            {
                createInfo.ImageSharingMode = SharingMode.Concurrent;
                createInfo.QueueFamilyIndexCount = 2;
                createInfo.PQueueFamilyIndices = queueFamilyIndices;
            }
            else
            {
                createInfo.ImageSharingMode = SharingMode.Exclusive;
                createInfo.QueueFamilyIndexCount = 0;
                createInfo.PQueueFamilyIndices = null;
            }

            if (!vk.TryGetDeviceExtension(vkInstance, device, out khrSwapChain)) Helper.ThrowException("VK_KHR_swapchain extension not found...");
            if (khrSwapChain.CreateSwapchain(device, in createInfo, null, out swapChain) != Result.Success) Helper.ThrowException("Failed to create Swap Chain...");

            khrSwapChain.GetSwapchainImages(device, swapChain, ref imageCount, null);
            swapChainImages = new Image[imageCount];
            fixed (Image* swapChainImagesPtr = swapChainImages)
            {
                khrSwapChain.GetSwapchainImages(device, swapChain, ref imageCount, swapChainImagesPtr);
            }
            swapChainImageFormat = surfaceFormat.Format;
            swapChainExtent = extent;
            Helper.WriteLog("Swap Chain created successfully...");
        }

        public static void CreateImageViews()
        {
            Helper.WriteLog("Creating Image Views...");
            swapChainImageViews = new ImageView[swapChainImages.Length];
            for (int i = 0; i < swapChainImages.Length; i++)
            {
                ImageViewCreateInfo createInfo = new()
                {
                    SType = StructureType.ImageViewCreateInfo,
                    Image = swapChainImages[i],
                    ViewType = ImageViewType.Type2D,
                    Format = swapChainImageFormat,
                    Components =
                    {
                        R = ComponentSwizzle.Identity,
                        G = ComponentSwizzle.Identity,
                        B = ComponentSwizzle.Identity,
                        A = ComponentSwizzle.Identity,
                    },
                    SubresourceRange =
                    {
                        AspectMask = ImageAspectFlags.ColorBit,
                        BaseMipLevel = 0,
                        LevelCount = 1,
                        BaseArrayLayer = 0,
                        LayerCount = 1,
                    }

                };
                if (vk.CreateImageView(device, in createInfo, null, out swapChainImageViews[i]) != Result.Success) Helper.ThrowException("Failed to create Image Views...");
            }
            Helper.WriteLog("Image Views created successfully...");
        }
    }
}
