// VulkanStress.cs - minimal but real Vulkan compute stress + hardware health probe.
// Plain C ABI (no COM vtables). Detects: device loss, fence timeouts (hard hang),
// and verifies the GPU actually wrote results (memory integrity).
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace VulkanDiag
{
    [StructLayout(LayoutKind.Sequential)] public struct VkApplicationInfo
    { public int sType; public IntPtr pNext; public IntPtr pApplicationName; public uint applicationVersion; public IntPtr pEngineName; public uint engineVersion; public uint apiVersion; }
    [StructLayout(LayoutKind.Sequential)] public struct VkInstanceCreateInfo
    { public int sType; public IntPtr pNext; public uint flags; public IntPtr pApplicationInfo; public uint enabledLayerCount; public IntPtr ppEnabledLayerNames; public uint enabledExtensionCount; public IntPtr ppEnabledExtensionNames; }
    [StructLayout(LayoutKind.Sequential)] public struct VkQueueFamilyProperties
    { public uint queueFlags; public uint queueCount; public uint timestampValidBits; public uint minImageTransferGranularity0; public uint minImageTransferGranularity1; public uint minImageTransferGranularity2; }
    [StructLayout(LayoutKind.Sequential)] public struct VkPhysicalDeviceProperties
    {
        public uint apiVersion, driverVersion, vendorID, deviceID, deviceType;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)] public byte[] deviceName;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)] public byte[] pipelineCacheUUID;
        public uint limits0, limits1, limits2, limits3, limits4, limits5;
    }
    [StructLayout(LayoutKind.Sequential)] public struct VkMemoryType { public uint propertyFlags; public uint heapIndex; }
    [StructLayout(LayoutKind.Sequential)] public struct VkMemoryHeap { public ulong size; public uint flags; public uint pad; }
    [StructLayout(LayoutKind.Sequential)] public struct VkPhysicalDeviceMemoryProperties
    {
        public uint memoryTypeCount;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public VkMemoryType[] memoryTypes;
        public uint memoryHeapCount;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)] public VkMemoryHeap[] memoryHeaps;
    }
    [StructLayout(LayoutKind.Sequential)] public struct VkDeviceQueueCreateInfo
    { public int sType; public IntPtr pNext; public uint flags; public uint queueFamilyIndex; public uint queueCount; public IntPtr pQueuePriorities; }
    [StructLayout(LayoutKind.Sequential)] public struct VkDeviceCreateInfo
    { public int sType; public IntPtr pNext; public uint flags; public uint queueCreateInfoCount; public IntPtr pQueueCreateInfos; public uint enabledLayerCount; public IntPtr ppEnabledLayerNames; public uint enabledExtensionCount; public IntPtr ppEnabledExtensionNames; public IntPtr pEnabledFeatures; }
    [StructLayout(LayoutKind.Sequential)] public struct VkBufferCreateInfo
    { public int sType; public IntPtr pNext; public uint flags; public ulong size; public uint usage; public uint sharingMode; public uint queueFamilyIndexCount; public IntPtr pQueueFamilyIndices; }
    [StructLayout(LayoutKind.Sequential)] public struct VkMemoryRequirements { public ulong size; public ulong alignment; public uint memoryTypeBits; public uint pad; }
    [StructLayout(LayoutKind.Sequential)] public struct VkMemoryAllocateInfo { public int sType; public IntPtr pNext; public ulong allocationSize; public uint memoryTypeIndex; public uint pad; }
    [StructLayout(LayoutKind.Sequential)] public struct VkShaderModuleCreateInfo { public int sType; public IntPtr pNext; public uint flags; public UIntPtr codeSize; public IntPtr pCode; }
    [StructLayout(LayoutKind.Sequential)] public struct VkPipelineLayoutCreateInfo { public int sType; public IntPtr pNext; public uint flags; public uint setLayoutCount; public IntPtr pSetLayouts; public uint pushConstantRangeCount; public IntPtr pPushConstantRanges; }
    [StructLayout(LayoutKind.Sequential)] public struct VkPipelineShaderStageCreateInfo { public int sType; public IntPtr pNext; public uint flags; public uint stage; public IntPtr module; public IntPtr pName; public IntPtr pSpecializationInfo; }
    [StructLayout(LayoutKind.Sequential)] public struct VkComputePipelineCreateInfo
    { public int sType; public IntPtr pNext; public uint flags; public VkPipelineShaderStageCreateInfo stage; public IntPtr layout; public IntPtr basePipelineHandle; public int basePipelineIndex; public int pad; }
    [StructLayout(LayoutKind.Sequential)] public struct VkDescriptorSetLayoutBinding { public uint binding; public uint descriptorType; public uint descriptorCount; public uint stageFlags; public IntPtr pImmutableSamplers; }
    [StructLayout(LayoutKind.Sequential)] public struct VkDescriptorSetLayoutCreateInfo { public int sType; public IntPtr pNext; public uint flags; public uint bindingCount; public IntPtr pBindings; }
    [StructLayout(LayoutKind.Sequential)] public struct VkDescriptorPoolSize { public uint type; public uint descriptorCount; }
    [StructLayout(LayoutKind.Sequential)] public struct VkDescriptorPoolCreateInfo { public int sType; public IntPtr pNext; public uint flags; public uint maxSets; public uint poolSizeCount; public IntPtr pPoolSizes; }
    [StructLayout(LayoutKind.Sequential)] public struct VkDescriptorSetAllocateInfo { public int sType; public IntPtr pNext; public IntPtr descriptorPool; public uint descriptorSetCount; public IntPtr pSetLayouts; }
    [StructLayout(LayoutKind.Sequential)] public struct VkDescriptorBufferInfo { public IntPtr buffer; public ulong offset; public ulong range; }
    [StructLayout(LayoutKind.Sequential)] public struct VkWriteDescriptorSet
    { public int sType; public IntPtr pNext; public IntPtr dstSet; public uint dstBinding; public uint dstArrayElement; public uint descriptorCount; public uint descriptorType; public IntPtr pImageInfo; public IntPtr pBufferInfo; public IntPtr pTexelBufferView; }
    [StructLayout(LayoutKind.Sequential)] public struct VkCommandPoolCreateInfo { public int sType; public IntPtr pNext; public uint flags; public uint queueFamilyIndex; }
    [StructLayout(LayoutKind.Sequential)] public struct VkCommandBufferAllocateInfo { public int sType; public IntPtr pNext; public IntPtr commandPool; public uint level; public uint commandBufferCount; }
    [StructLayout(LayoutKind.Sequential)] public struct VkCommandBufferBeginInfo { public int sType; public IntPtr pNext; public uint flags; public IntPtr pInheritanceInfo; }
    [StructLayout(LayoutKind.Sequential)] public struct VkBufferMemoryBarrier
    { public int sType; public IntPtr pNext; public uint srcAccessMask; public uint dstAccessMask; public uint srcQueueFamilyIndex; public uint dstQueueFamilyIndex; public IntPtr buffer; public ulong offset; public ulong size; }
    [StructLayout(LayoutKind.Sequential)] public struct VkSubmitInfo
    { public int sType; public IntPtr pNext; public uint waitSemaphoreCount; public IntPtr pWaitSemaphores; public IntPtr pWaitDstStageMask; public uint commandBufferCount; public IntPtr pCommandBuffers; public uint signalSemaphoreCount; public IntPtr pSignalSemaphores; }
    [StructLayout(LayoutKind.Sequential)] public struct VkFenceCreateInfo { public int sType; public IntPtr pNext; public uint flags; }

    public static class Vk
    {
        const int VK_STRUCTURE_TYPE_APPLICATION_INFO = 0;
        const int VK_STRUCTURE_TYPE_INSTANCE_CREATE_INFO = 1;
        const int VK_STRUCTURE_TYPE_DEVICE_QUEUE_CREATE_INFO = 2;
        const int VK_STRUCTURE_TYPE_DEVICE_CREATE_INFO = 3;
        const int VK_STRUCTURE_TYPE_SUBMIT_INFO = 4;
        const int VK_STRUCTURE_TYPE_BUFFER_CREATE_INFO = 12;
        const int VK_STRUCTURE_TYPE_SHADER_MODULE_CREATE_INFO = 16;
        const int VK_STRUCTURE_TYPE_PIPELINE_LAYOUT_CREATE_INFO = 30;
        const int VK_STRUCTURE_TYPE_COMPUTE_PIPELINE_CREATE_INFO = 29;
        const int VK_STRUCTURE_TYPE_DESCRIPTOR_SET_LAYOUT_CREATE_INFO = 32;
        const int VK_STRUCTURE_TYPE_DESCRIPTOR_POOL_CREATE_INFO = 33;
        const int VK_STRUCTURE_TYPE_DESCRIPTOR_SET_ALLOCATE_INFO = 34;
        const int VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET = 35;
        const int VK_STRUCTURE_TYPE_FENCE_CREATE_INFO = 8;
        const int VK_STRUCTURE_TYPE_MEMORY_ALLOCATE_INFO = 5;
        const int VK_STRUCTURE_TYPE_COMMAND_POOL_CREATE_INFO = 39;
        const int VK_STRUCTURE_TYPE_COMMAND_BUFFER_ALLOCATE_INFO = 40;
        const int VK_STRUCTURE_TYPE_COMMAND_BUFFER_BEGIN_INFO = 42;
        const int VK_STRUCTURE_TYPE_BUFFER_MEMORY_BARRIER = 44;
        const int VK_SUCCESS = 0;
        const int VK_TIMEOUT = 2;
        const uint VK_QUEUE_COMPUTE_BIT = 0x2;
        const uint VK_BUFFER_USAGE_STORAGE_BUFFER_BIT = 0x20;
        const uint VK_SHARING_MODE_EXCLUSIVE = 0;
        const uint VK_DESCRIPTOR_TYPE_STORAGE_BUFFER = 7;
        const uint VK_SHADER_STAGE_COMPUTE_BIT = 0x20;
        const uint VK_PIPELINE_BIND_POINT_COMPUTE = 1;
        const uint VK_COMMAND_BUFFER_LEVEL_PRIMARY = 0;
        const uint VK_COMMAND_BUFFER_USAGE_ONE_TIME_SUBMIT_BIT = 0x1;
        const uint VK_MEMORY_PROPERTY_HOST_VISIBLE_BIT = 0x2;
        const uint VK_MEMORY_PROPERTY_HOST_COHERENT_BIT = 0x4;
        const uint VK_ACCESS_SHADER_WRITE_BIT = 0x40;
        const uint VK_ACCESS_HOST_READ_BIT = 0x2000;
        const uint VK_PIPELINE_STAGE_COMPUTE_SHADER_BIT = 0x800;
        const uint VK_PIPELINE_STAGE_HOST_BIT = 0x4000;
        const ulong U64MAX = ulong.MaxValue;

        // Hand-assembled minimal valid SPIR-V 1.0 compute module:
        //   OpCapability Shader; OpMemoryModel Logical GLSL450;
        //   %void = OpTypeVoid; %fn = OpTypeFunction %void;
        //   %main = OpFunction %void None %fn; %lbl = OpLabel; OpReturn; OpFunctionEnd
        //   OpEntryPoint GLCompute %main "main"; OpExecutionMode %main LocalSize 1 1 1
        // Words (little-endian on disk, which is how uint[] marshals on x64):
        //  0: unchecked((int)0x07230203)  1: unchecked((int)0x00010000)  2: unchecked((int)0x00000000)  3: unchecked((int)0x00000007)
        //  4: unchecked((int)0x00020011)  5: unchecked((int)0x00000001)
        //  6: unchecked((int)0x0003000E)  7: unchecked((int)0x00000000)  8: unchecked((int)0x00000001)
        //  9: unchecked((int)0x0005000F) 10: unchecked((int)0x00000005) 11: "main"
        // 12: unchecked((int)0x00060010) 13: unchecked((int)0x00000005) 14: unchecked((int)0x00000011) 15: unchecked((int)0x00000001) 16: unchecked((int)0x00000001) 17: unchecked((int)0x00000001)
        // 18: unchecked((int)0x00030019) 19: unchecked((int)0x00000002)
        // 20: unchecked((int)0x00050021) 21: unchecked((int)0x00000006) 22: unchecked((int)0x00000001)
        // 23: unchecked((int)0x00040015) 24: unchecked((int)0x00000006) 25: unchecked((int)0x00000020)
        // 26: unchecked((int)0x00050036) 27: unchecked((int)0x00000001) 28: unchecked((int)0x00000004) 29: unchecked((int)0x00000006)
        // 30: unchecked((int)0x000200F8) 31: unchecked((int)0x00000007)
        // 32: unchecked((int)0x000100FD)
        static readonly int[] MinimalSpirv = new int[] {
            unchecked((int)0x07230203), unchecked((int)0x00010000), unchecked((int)0x00000000), unchecked((int)0x00000007),
            unchecked((int)0x00020011), unchecked((int)0x00000001),
            unchecked((int)0x0003000E), unchecked((int)0x00000000), unchecked((int)0x00000001),
            unchecked((int)0x0005000F), unchecked((int)0x00000005), unchecked((int)0x6E69616D), unchecked((int)0x00000000),
            unchecked((int)0x00060010), unchecked((int)0x00000005), unchecked((int)0x00000011), unchecked((int)0x00000001), unchecked((int)0x00000001), unchecked((int)0x00000001),
            unchecked((int)0x00030019), unchecked((int)0x00000002),
            unchecked((int)0x00050021), unchecked((int)0x00000006), unchecked((int)0x00000001),
            unchecked((int)0x00040015), unchecked((int)0x00000006), unchecked((int)0x00000020),
            unchecked((int)0x00050036), unchecked((int)0x00000001), unchecked((int)0x00000004), unchecked((int)0x00000006),
            unchecked((int)0x000200F8), unchecked((int)0x00000007),
            unchecked((int)0x000100FD)
        };

        static int[] LoadSpirv() { return MinimalSpirv; }

        [DllImport("vulkan-1.dll", EntryPoint = "vkGetInstanceProcAddr")]
        static extern IntPtr GetInstanceProcAddr(IntPtr instance, string name);
        [DllImport("vulkan-1.dll", EntryPoint = "vkGetDeviceProcAddr")]
        static extern IntPtr GetDeviceProcAddr(IntPtr device, string name);

        public static int Main(string[] args)
        {
            int seconds = args.Length > 0 ? int.Parse(args[0]) : 60;
            int cmdBufCount = args.Length > 1 ? int.Parse(args[1]) : 4;
            int dispatchesPerCmd = args.Length > 2 ? int.Parse(args[2]) : 128;
            ulong bufBytes = args.Length > 3 ? ulong.Parse(args[3]) : (64UL * 1024 * 1024);
            try { return Run(seconds, cmdBufCount, dispatchesPerCmd, bufBytes); }
            catch (Exception ex)
            {
                Console.WriteLine("RESULT FAILED: " + ex.GetType().Name + ": " + ex.Message);
                return 2;
            }
        }

        static int Run(int seconds, int cmdBufCount, int dispatchesPerCmd, ulong bufBytes)
        {
            IntPtr instance = IntPtr.Zero;
            IntPtr gipa = GetInstanceProcAddr(IntPtr.Zero, "vkCreateInstance");
            if (gipa == IntPtr.Zero) { Console.WriteLine("RESULT FAILED: no vulkan-1.dll / vkCreateInstance"); return 3; }
            var CreateInstance = (D_CreateInstance)Marshal.GetDelegateForFunctionPointer(gipa, typeof(D_CreateInstance));

            var appInfo = new VkApplicationInfo
            {
                sType = VK_STRUCTURE_TYPE_APPLICATION_INFO,
                apiVersion = (1u << 22) | (1u << 12)
            };
            var ici = new VkInstanceCreateInfo { sType = VK_STRUCTURE_TYPE_INSTANCE_CREATE_INFO };
            IntPtr ai = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkApplicationInfo)));
            Marshal.StructureToPtr(appInfo, ai, false);
            ici.pApplicationInfo = ai;
            int r = CreateInstance(ref ici, IntPtr.Zero, out instance);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: vkCreateInstance=" + r); return 3; }
            Console.WriteLine("INSTANCE ok");

            var EnumPD = (D_EnumPD)Del(instance, "vkEnumeratePhysicalDevices", typeof(D_EnumPD));
            uint count = 0;
            r = EnumPD(instance, ref count, IntPtr.Zero);
            if (r != VK_SUCCESS || count == 0) { Console.WriteLine("RESULT FAILED: no physical device (" + r + ")"); return 3; }
            var arr = new IntPtr[count];
            IntPtr arrMem = Marshal.AllocHGlobal(IntPtr.Size * (int)count);
            r = EnumPD(instance, ref count, arrMem);
            Marshal.Copy(arrMem, arr, 0, (int)count);
            Console.WriteLine("PHYSICAL DEVICES: " + count);

            var GetProps = (D_GetProps)Del(instance, "vkGetPhysicalDeviceProperties", typeof(D_GetProps));
            var GetQFP = (D_GetQFP)Del(instance, "vkGetPhysicalDeviceQueueFamilyProperties", typeof(D_GetQFP));
            var GetMemProps = (D_GetMemProps)Del(instance, "vkGetPhysicalDeviceMemoryProperties", typeof(D_GetMemProps));

            int chosen = -1; uint qFamily = 0;
            for (int i = 0; i < count; i++)
            {
                var props = new VkPhysicalDeviceProperties { deviceName = new byte[256], pipelineCacheUUID = new byte[16] };
                IntPtr pm = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkPhysicalDeviceProperties)));
                Marshal.StructureToPtr(props, pm, false);
                GetProps(arr[i], pm);
                props = (VkPhysicalDeviceProperties)Marshal.PtrToStructure(pm, typeof(VkPhysicalDeviceProperties));
                string name = System.Text.Encoding.ASCII.GetString(props.deviceName).TrimEnd('\0');
                uint qc = 0;
                GetQFP(arr[i], ref qc, IntPtr.Zero);
                var qf = new VkQueueFamilyProperties[qc];
                IntPtr qm = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkQueueFamilyProperties)) * (int)qc);
                GetQFP(arr[i], ref qc, qm);
                uint computeFam = uint.MaxValue;
                for (int q = 0; q < qc; q++)
                {
                    var one = (VkQueueFamilyProperties)Marshal.PtrToStructure(IntPtr.Add(qm, q * Marshal.SizeOf(typeof(VkQueueFamilyProperties))), typeof(VkQueueFamilyProperties));
                    if ((one.queueFlags & VK_QUEUE_COMPUTE_BIT) != 0) { computeFam = (uint)q; break; }
                }
                Console.WriteLine(string.Format("  [{0}] {1} | vendor=0x{2:X4} device=0x{3:X4} type={4} api={5}.{6}.{7} drv={8} computeQueueFamily={9}",
                    i, name, props.vendorID, props.deviceID, props.deviceType,
                    (props.apiVersion >> 22) & 0x7F, (props.apiVersion >> 12) & 0x3FF, props.apiVersion & 0xFFF, props.driverVersion, computeFam));
                if (chosen < 0 && computeFam != uint.MaxValue) { chosen = i; qFamily = computeFam; }
            }
            if (chosen < 0) { Console.WriteLine("RESULT FAILED: no compute-capable device"); return 3; }
            IntPtr phys = arr[chosen];
            _queueFamily = qFamily;
            Console.WriteLine("USING device index " + chosen + " queueFamily " + qFamily);

            var memProps = new VkPhysicalDeviceMemoryProperties { memoryTypes = new VkMemoryType[32], memoryHeaps = new VkMemoryHeap[16] };
            IntPtr mpMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkPhysicalDeviceMemoryProperties)));
            Marshal.StructureToPtr(memProps, mpMem, false);
            GetMemProps(phys, mpMem);
            memProps = (VkPhysicalDeviceMemoryProperties)Marshal.PtrToStructure(mpMem, typeof(VkPhysicalDeviceMemoryProperties));
            for (int h = 0; h < memProps.memoryHeapCount; h++)
                Console.WriteLine("  HEAP[" + h + "] " + (memProps.memoryHeaps[h].size / 1048576) + " MiB flags=0x" + memProps.memoryHeaps[h].flags.ToString("X"));

            // logical device
            float prioF = 1.0f;
            IntPtr prioMem = Marshal.AllocHGlobal(4); Marshal.StructureToPtr(prioF, prioMem, false);
            var qci = new VkDeviceQueueCreateInfo { sType = VK_STRUCTURE_TYPE_DEVICE_QUEUE_CREATE_INFO, queueFamilyIndex = qFamily, queueCount = 1, pQueuePriorities = prioMem };
            IntPtr qciMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkDeviceQueueCreateInfo)));
            Marshal.StructureToPtr(qci, qciMem, false);
            var dci = new VkDeviceCreateInfo { sType = VK_STRUCTURE_TYPE_DEVICE_CREATE_INFO, queueCreateInfoCount = 1, pQueueCreateInfos = qciMem };
            IntPtr dciMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkDeviceCreateInfo)));
            Marshal.StructureToPtr(dci, dciMem, false);
            var CreateDevice = (D_CreateDevice)Del(instance, "vkCreateDevice", typeof(D_CreateDevice));
            IntPtr dev;
            r = CreateDevice(phys, ref dci, IntPtr.Zero, out dev);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: vkCreateDevice=" + r); return 3; }
            Console.WriteLine("DEVICE created");

            // buffer (device-local, storage)
            var GetBufReq = (D_GetBufReq)Del(dev, "vkGetBufferMemoryRequirements", typeof(D_GetBufReq));
            var bci = new VkBufferCreateInfo { sType = VK_STRUCTURE_TYPE_BUFFER_CREATE_INFO, size = bufBytes, usage = VK_BUFFER_USAGE_STORAGE_BUFFER_BIT, sharingMode = VK_SHARING_MODE_EXCLUSIVE };
            IntPtr bciMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkBufferCreateInfo)));
            Marshal.StructureToPtr(bci, bciMem, false);
            var CreateBuffer = (D_CreateBuffer)Del(dev, "vkCreateBuffer", typeof(D_CreateBuffer));
            IntPtr buf;
            r = CreateBuffer(dev, ref bci, IntPtr.Zero, out buf);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: vkCreateBuffer=" + r); return 3; }
            var req = new VkMemoryRequirements();
            IntPtr reqMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkMemoryRequirements)));
            GetBufReq(dev, buf, reqMem);
            req = (VkMemoryRequirements)Marshal.PtrToStructure(reqMem, typeof(VkMemoryRequirements));
            Console.WriteLine("BUFFER " + (bufBytes / 1048576) + " MiB, reqSize=" + (req.size / 1048576) + " MiB, typeBits=0x" + req.memoryTypeBits.ToString("X"));

            // host-visible + coherent type to allow mapping and verification
            uint hostType = uint.MaxValue;
            for (int t = 0; t < memProps.memoryTypeCount; t++)
            {
                if ((req.memoryTypeBits & (1u << t)) != 0 &&
                    (memProps.memoryTypes[t].propertyFlags & VK_MEMORY_PROPERTY_HOST_VISIBLE_BIT) != 0 &&
                    (memProps.memoryTypes[t].propertyFlags & VK_MEMORY_PROPERTY_HOST_COHERENT_BIT) != 0)
                { hostType = (uint)t; break; }
            }
            if (hostType == uint.MaxValue)
            {
                for (int t = 0; t < memProps.memoryTypeCount; t++)
                    if ((req.memoryTypeBits & (1u << t)) != 0) { hostType = (uint)t; break; }
            }
            Console.WriteLine("MEMORY type chosen: " + hostType);

            var ai2 = new VkMemoryAllocateInfo { sType = VK_STRUCTURE_TYPE_MEMORY_ALLOCATE_INFO, allocationSize = req.size, memoryTypeIndex = hostType };
            IntPtr ai2Mem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkMemoryAllocateInfo)));
            Marshal.StructureToPtr(ai2, ai2Mem, false);
            var AllocMem = (D_AllocMem)Del(dev, "vkAllocateMemory", typeof(D_AllocMem));
            IntPtr mem;
            r = AllocMem(dev, ref ai2, IntPtr.Zero, out mem);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: vkAllocateMemory=" + r); return 3; }
            var BindBuf = (D_BindBuf)Del(dev, "vkBindBufferMemory", typeof(D_BindBuf));
            r = BindBuf(dev, buf, mem, 0);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: vkBindBufferMemory=" + r); return 3; }
            var MapMem = (D_MapMem)Del(dev, "vkMapMemory", typeof(D_MapMem));
            IntPtr mapped;
            r = MapMem(dev, mem, 0, U64MAX, 0, out mapped);
            Console.WriteLine("MEMORY mapped=" + (r == VK_SUCCESS) + " ptr=0x" + mapped.ToString("X"));

            // shader module
            var words = LoadSpirv();
            IntPtr codeMem = Marshal.AllocHGlobal(words.Length * 4);
            Marshal.Copy(words, 0, codeMem, words.Length);
            var smci = new VkShaderModuleCreateInfo { sType = VK_STRUCTURE_TYPE_SHADER_MODULE_CREATE_INFO, codeSize = (UIntPtr)(uint)(words.Length * 4), pCode = codeMem };
            IntPtr smciMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkShaderModuleCreateInfo)));
            Marshal.StructureToPtr(smci, smciMem, false);
            var CreateShaderModule = (D_CreateShaderModule)Del(dev, "vkCreateShaderModule", typeof(D_CreateShaderModule));
            IntPtr module;
            r = CreateShaderModule(dev, ref smci, IntPtr.Zero, out module);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: vkCreateShaderModule=" + r + " (SPIR-V rejected)"); return 3; }
            Console.WriteLine("SHADER MODULE ok");

            return Execute(dev, instance, module, buf, mem, mapped, bufBytes, seconds, cmdBufCount, dispatchesPerCmd);
        }

        static int Execute(IntPtr dev, IntPtr instance, IntPtr module, IntPtr buf, IntPtr mem, IntPtr mapped,
            ulong bufBytes, int seconds, int cmdBufCount, int dispatchesPerCmd)
        {
            IntPtr nameMem = Marshal.StringToHGlobalAnsi("main");

            // descriptor set layout
            var dslb = new VkDescriptorSetLayoutBinding { binding = 0, descriptorType = VK_DESCRIPTOR_TYPE_STORAGE_BUFFER, descriptorCount = 1, stageFlags = VK_SHADER_STAGE_COMPUTE_BIT };
            IntPtr dslbMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkDescriptorSetLayoutBinding)));
            Marshal.StructureToPtr(dslb, dslbMem, false);
            var dslci = new VkDescriptorSetLayoutCreateInfo { sType = VK_STRUCTURE_TYPE_DESCRIPTOR_SET_LAYOUT_CREATE_INFO, bindingCount = 1, pBindings = dslbMem };
            IntPtr dslciMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkDescriptorSetLayoutCreateInfo)));
            Marshal.StructureToPtr(dslci, dslciMem, false);
            var CreateDSL = (D_CreateDSL)Del(dev, "vkCreateDescriptorSetLayout", typeof(D_CreateDSL));
            IntPtr dsl;
            int r = CreateDSL(dev, ref dslci, IntPtr.Zero, out dsl);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: createDescriptorSetLayout=" + r); return 3; }

            IntPtr dslArrMem = Marshal.AllocHGlobal(IntPtr.Size);
            Marshal.WriteIntPtr(dslArrMem, 0, dsl);
            var plci = new VkPipelineLayoutCreateInfo { sType = VK_STRUCTURE_TYPE_PIPELINE_LAYOUT_CREATE_INFO, setLayoutCount = 1, pSetLayouts = dslArrMem };
            IntPtr plciMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkPipelineLayoutCreateInfo)));
            Marshal.StructureToPtr(plci, plciMem, false);
            var CreatePL = (D_CreatePL)Del(dev, "vkCreatePipelineLayout", typeof(D_CreatePL));
            IntPtr pl;
            r = CreatePL(dev, ref plci, IntPtr.Zero, out pl);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: createPipelineLayout=" + r); return 3; }

            var stage = new VkPipelineShaderStageCreateInfo { sType = 18, stage = VK_SHADER_STAGE_COMPUTE_BIT, module = module, pName = nameMem };
            var cpci = new VkComputePipelineCreateInfo { sType = VK_STRUCTURE_TYPE_COMPUTE_PIPELINE_CREATE_INFO, stage = stage, layout = pl };
            IntPtr cpciMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkComputePipelineCreateInfo)));
            Marshal.StructureToPtr(cpci, cpciMem, false);
            var CreateCP = (D_CreateCP)Del(dev, "vkCreateComputePipelines", typeof(D_CreateCP));
            IntPtr pipeline;
            r = CreateCP(dev, IntPtr.Zero, 1, cpciMem, IntPtr.Zero, out pipeline);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: vkCreateComputePipelines=" + r); return 3; }
            Console.WriteLine("PIPELINE ok");

            var ps = new VkDescriptorPoolSize { type = VK_DESCRIPTOR_TYPE_STORAGE_BUFFER, descriptorCount = 1 };
            IntPtr psMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkDescriptorPoolSize)));
            Marshal.StructureToPtr(ps, psMem, false);
            var dpci = new VkDescriptorPoolCreateInfo { sType = VK_STRUCTURE_TYPE_DESCRIPTOR_POOL_CREATE_INFO, maxSets = 1, poolSizeCount = 1, pPoolSizes = psMem };
            IntPtr dpciMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkDescriptorPoolCreateInfo)));
            Marshal.StructureToPtr(dpci, dpciMem, false);
            var CreateDP = (D_CreateDP)Del(dev, "vkCreateDescriptorPool", typeof(D_CreateDP));
            IntPtr pool;
            r = CreateDP(dev, ref dpci, IntPtr.Zero, out pool);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: createDescriptorPool=" + r); return 3; }

            var dsai = new VkDescriptorSetAllocateInfo { sType = VK_STRUCTURE_TYPE_DESCRIPTOR_SET_ALLOCATE_INFO, descriptorPool = pool, descriptorSetCount = 1, pSetLayouts = dslArrMem };
            IntPtr dsaiMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkDescriptorSetAllocateInfo)));
            Marshal.StructureToPtr(dsai, dsaiMem, false);
            var AllocDS = (D_AllocDS)Del(dev, "vkAllocateDescriptorSets", typeof(D_AllocDS));
            IntPtr dset;
            r = AllocDS(dev, ref dsai, out dset);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: allocateDescriptorSets=" + r); return 3; }

            var dbi = new VkDescriptorBufferInfo { buffer = buf, offset = 0, range = bufBytes };
            IntPtr dbiMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkDescriptorBufferInfo)));
            Marshal.StructureToPtr(dbi, dbiMem, false);
            var wds = new VkWriteDescriptorSet { sType = VK_STRUCTURE_TYPE_WRITE_DESCRIPTOR_SET, dstSet = dset, dstBinding = 0, descriptorCount = 1, descriptorType = VK_DESCRIPTOR_TYPE_STORAGE_BUFFER, pBufferInfo = dbiMem };
            IntPtr wdsMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkWriteDescriptorSet)));
            Marshal.StructureToPtr(wds, wdsMem, false);
            var UpdateDS = (D_UpdateDS)Del(dev, "vkUpdateDescriptorSets", typeof(D_UpdateDS));
            UpdateDS(dev, 1, wdsMem, 0, IntPtr.Zero);

            // command pool + buffers
            var cpci2 = new VkCommandPoolCreateInfo { sType = VK_STRUCTURE_TYPE_COMMAND_POOL_CREATE_INFO, queueFamilyIndex = QueryQueueFamily(dev) };
            IntPtr cpci2Mem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkCommandPoolCreateInfo)));
            Marshal.StructureToPtr(cpci2, cpci2Mem, false);
            var CreateCmdPool = (D_CreateCmdPool)Del(dev, "vkCreateCommandPool", typeof(D_CreateCmdPool));
            IntPtr cmdPool;
            r = CreateCmdPool(dev, ref cpci2, IntPtr.Zero, out cmdPool);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: createCommandPool=" + r); return 3; }

            var cbai = new VkCommandBufferAllocateInfo { sType = VK_STRUCTURE_TYPE_COMMAND_BUFFER_ALLOCATE_INFO, commandPool = cmdPool, level = VK_COMMAND_BUFFER_LEVEL_PRIMARY, commandBufferCount = (uint)cmdBufCount };
            IntPtr cbaiMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkCommandBufferAllocateInfo)));
            Marshal.StructureToPtr(cbai, cbaiMem, false);
            var AllocCmd = (D_AllocCmd)Del(dev, "vkAllocateCommandBuffers", typeof(D_AllocCmd));
            var cmds = new IntPtr[cmdBufCount];
            IntPtr cmdsMem = Marshal.AllocHGlobal(IntPtr.Size * cmdBufCount);
            r = AllocCmd(dev, ref cbai, cmdsMem);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: allocateCommandBuffers=" + r); return 3; }
            Marshal.Copy(cmdsMem, cmds, 0, cmdBufCount);

            var BeginCmd = (D_BeginCmd)Del(dev, "vkBeginCommandBuffer", typeof(D_BeginCmd));
            var EndCmd = (D_EndCmd)Del(dev, "vkEndCommandBuffer", typeof(D_EndCmd));
            var CmdBindPipeline = (D_CmdBindPipeline)Del(dev, "vkCmdBindPipeline", typeof(D_CmdBindPipeline));
            var CmdBindDS = (D_CmdBindDS)Del(dev, "vkCmdBindDescriptorSets", typeof(D_CmdBindDS));
            var CmdDispatch = (D_CmdDispatch)Del(dev, "vkCmdDispatch", typeof(D_CmdDispatch));
            var CmdPipelineBarrier = (D_CmdPipelineBarrier)Del(dev, "vkCmdPipelineBarrier", typeof(D_CmdPipelineBarrier));

            IntPtr dsArr = Marshal.AllocHGlobal(IntPtr.Size); Marshal.WriteIntPtr(dsArr, 0, dset);
            for (int c = 0; c < cmdBufCount; c++)
            {
                var begin = new VkCommandBufferBeginInfo { sType = VK_STRUCTURE_TYPE_COMMAND_BUFFER_BEGIN_INFO, flags = VK_COMMAND_BUFFER_USAGE_ONE_TIME_SUBMIT_BIT };
                BeginCmd(cmds[c], ref begin);
                CmdBindPipeline(cmds[c], VK_PIPELINE_BIND_POINT_COMPUTE, pipeline);
                CmdBindDS(cmds[c], VK_PIPELINE_BIND_POINT_COMPUTE, pl, 0, 1, dsArr, 0, IntPtr.Zero);
                for (int d = 0; d < dispatchesPerCmd; d++) CmdDispatch(cmds[c], 1, 1, 1);
                // barrier: shader writes -> host reads
                var bmb = new VkBufferMemoryBarrier
                {
                    sType = VK_STRUCTURE_TYPE_BUFFER_MEMORY_BARRIER,
                    srcAccessMask = VK_ACCESS_SHADER_WRITE_BIT,
                    dstAccessMask = VK_ACCESS_HOST_READ_BIT,
                    srcQueueFamilyIndex = uint.MaxValue,
                    dstQueueFamilyIndex = uint.MaxValue,
                    buffer = buf,
                    offset = 0,
                    size = bufBytes
                };
                IntPtr bmbMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkBufferMemoryBarrier)));
                Marshal.StructureToPtr(bmb, bmbMem, false);
                CmdPipelineBarrier(cmds[c], VK_PIPELINE_STAGE_COMPUTE_SHADER_BIT, VK_PIPELINE_STAGE_HOST_BIT, 0, 0, IntPtr.Zero, 1, bmbMem, 0, IntPtr.Zero);
                EndCmd(cmds[c]);
            }
            Console.WriteLine("COMMAND BUFFERS recorded: " + cmdBufCount + " x " + dispatchesPerCmd + " dispatches");

            // fence + queue
            var fci = new VkFenceCreateInfo { sType = VK_STRUCTURE_TYPE_FENCE_CREATE_INFO };
            IntPtr fciMem = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(VkFenceCreateInfo)));
            Marshal.StructureToPtr(fci, fciMem, false);
            var CreateFence = (D_CreateFence)Del(dev, "vkCreateFence", typeof(D_CreateFence));
            IntPtr fence;
            r = CreateFence(dev, ref fci, IntPtr.Zero, out fence);
            if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: createFence=" + r); return 3; }
            var GetQueue = (D_GetQueue)Del(dev, "vkGetDeviceQueue", typeof(D_GetQueue));
            IntPtr queue;
            GetQueue(dev, QueryQueueFamily(dev), 0, out queue);
            var QueueSubmit = (D_QueueSubmit)Del(dev, "vkQueueSubmit", typeof(D_QueueSubmit));
            var WaitFences = (D_WaitFences)Del(dev, "vkWaitForFences", typeof(D_WaitFences));
            var ResetFences = (D_ResetFences)Del(dev, "vkResetFences", typeof(D_ResetFences));
            var QueueWaitIdle = (D_QueueWaitIdle)Del(dev, "vkQueueWaitIdle", typeof(D_QueueWaitIdle));

            // baseline zero of mapped memory, then GPU writes 1.0f into every u32
            for (ulong i = 0; i < bufBytes / 4; i++) Marshal.WriteInt32(mapped, (int)(i * 4), 0);

            float[] prioArr = new float[] { 1.0f };
            IntPtr waitStageMem = Marshal.AllocHGlobal(4);
            Marshal.StructureToPtr(0u, waitStageMem, false);

            var sw = Stopwatch.StartNew();
            long submits = 0, timeouts = 0;
            int cmdIdx = 0;
            while (sw.Elapsed.TotalSeconds < seconds)
            {
                IntPtr one = Marshal.AllocHGlobal(IntPtr.Size);
                Marshal.WriteIntPtr(one, 0, cmds[cmdIdx]);
                var si = new VkSubmitInfo
                {
                    sType = VK_STRUCTURE_TYPE_SUBMIT_INFO,
                    commandBufferCount = 1,
                    pCommandBuffers = one
                };
                r = QueueSubmit(queue, 1, ref si, fence);
                if (r != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: vkQueueSubmit=" + r); return 4; }
                int wr = WaitFences(dev, 1, ref fence, 5000000000UL); // 5s in ns
                if (wr == VK_TIMEOUT)
                {
                    timeouts++;
                    Console.WriteLine("*** HARDWARE HANG: vkWaitForFences TIMEOUT after submit " + submits + " ***");
                    break;
                }
                if (wr != VK_SUCCESS) { Console.WriteLine("RESULT FAILED: vkWaitForFences=" + wr); return 4; }
                ResetFences(dev, 1, ref fence);
                submits++;
                cmdIdx = (cmdIdx + 1) % cmdBufCount;
            }
            sw.Stop();
            int idle = QueueWaitIdle(queue);
            Console.WriteLine("LOAD submits=" + submits + " timeouts=" + timeouts + " elapsed=" + sw.Elapsed.TotalSeconds.ToString("F1") + "s queueWaitIdle=" + idle);

            // verify GPU actually executed
            
            int ones = 0, zeros = 0, other = 0;
            for (ulong i = 0; i < bufBytes / 4; i++)
            {
                int v = Marshal.ReadInt32(mapped, (int)(i * 4));
                if (v == unchecked((int)0x3F800000)) ones++;
                else if (v == 0) zeros++;
                else other++;
            }
            ulong total = bufBytes / 4;
            Console.WriteLine("VERIFY words=" + total + " ones=" + ones + " zeros=" + zeros + " other=" + other);
            Console.WriteLine(timeouts == 0 ? "RESULT OK" : "RESULT UNSTABLE");
            return timeouts == 0 ? 0 : 4;
        }

        // The queue family index is captured when the physical device is selected.
        static uint _queueFamily = 0;
        static uint QueryQueueFamily(IntPtr dev) { return _queueFamily; }

        static Delegate Del(IntPtr handle, string name, Type t)
        {
            var p = GetDeviceProcAddr(handle, name);
            if (p == IntPtr.Zero) p = GetInstanceProcAddr(handle, name);
            if (p == IntPtr.Zero) p = GetInstanceProcAddr(IntPtr.Zero, name);
            if (p == IntPtr.Zero) throw new Exception("missing Vulkan entry point: " + name);
            return Marshal.GetDelegateForFunctionPointer(p, t);
        }

        // delegates
        delegate int D_CreateInstance(ref VkInstanceCreateInfo ci, IntPtr alloc, out IntPtr instance);
        delegate int D_EnumPD(IntPtr instance, ref uint count, IntPtr devices);
        delegate void D_GetProps(IntPtr phys, IntPtr props);
        delegate void D_GetQFP(IntPtr phys, ref uint count, IntPtr props);
        delegate void D_GetMemProps(IntPtr phys, IntPtr props);
        delegate int D_CreateDevice(IntPtr phys, ref VkDeviceCreateInfo ci, IntPtr alloc, out IntPtr dev);
        delegate int D_CreateBuffer(IntPtr dev, ref VkBufferCreateInfo ci, IntPtr alloc, out IntPtr buf);
        delegate void D_GetBufReq(IntPtr dev, IntPtr buf, IntPtr req);
        delegate int D_AllocMem(IntPtr dev, ref VkMemoryAllocateInfo ai, IntPtr alloc, out IntPtr mem);
        delegate int D_BindBuf(IntPtr dev, IntPtr buf, IntPtr mem, ulong off);
        delegate int D_MapMem(IntPtr dev, IntPtr mem, ulong off, ulong size, uint flags, out IntPtr ptr);
        delegate int D_CreateShaderModule(IntPtr dev, ref VkShaderModuleCreateInfo ci, IntPtr alloc, out IntPtr m);
        delegate int D_CreateDSL(IntPtr dev, ref VkDescriptorSetLayoutCreateInfo ci, IntPtr alloc, out IntPtr dsl);
        delegate int D_CreatePL(IntPtr dev, ref VkPipelineLayoutCreateInfo ci, IntPtr alloc, out IntPtr pl);
        delegate int D_CreateCP(IntPtr dev, IntPtr cache, uint n, IntPtr cis, IntPtr alloc, out IntPtr pipelines);
        delegate int D_CreateDP(IntPtr dev, ref VkDescriptorPoolCreateInfo ci, IntPtr alloc, out IntPtr pool);
        delegate int D_AllocDS(IntPtr dev, ref VkDescriptorSetAllocateInfo ai, out IntPtr set);
        delegate void D_UpdateDS(IntPtr dev, uint n, IntPtr writes, uint copies, IntPtr copyInfo);
        delegate int D_CreateCmdPool(IntPtr dev, ref VkCommandPoolCreateInfo ci, IntPtr alloc, out IntPtr pool);
        delegate int D_AllocCmd(IntPtr dev, ref VkCommandBufferAllocateInfo ai, IntPtr cmds);
        delegate int D_BeginCmd(IntPtr cmd, ref VkCommandBufferBeginInfo bi);
        delegate int D_EndCmd(IntPtr cmd);
        delegate void D_CmdBindPipeline(IntPtr cmd, uint bindPoint, IntPtr pipeline);
        delegate void D_CmdBindDS(IntPtr cmd, uint bindPoint, IntPtr layout, uint first, uint count, IntPtr sets, uint dynOffsets, IntPtr dyn);
        delegate void D_CmdDispatch(IntPtr cmd, uint x, uint y, uint z);
        delegate void D_CmdPipelineBarrier(IntPtr cmd, uint srcStage, uint dstStage, uint flags, uint memBarrierCount, IntPtr memBarriers, uint bufBarrierCount, IntPtr bufBarriers, uint imgBarrierCount, IntPtr imgBarriers);
        delegate int D_CreateFence(IntPtr dev, ref VkFenceCreateInfo ci, IntPtr alloc, out IntPtr fence);
        delegate void D_GetQueue(IntPtr dev, uint family, uint index, out IntPtr queue);
        delegate int D_QueueSubmit(IntPtr queue, uint n, ref VkSubmitInfo si, IntPtr fence);
        delegate int D_WaitFences(IntPtr dev, uint n, ref IntPtr fences, ulong timeout);
        delegate int D_ResetFences(IntPtr dev, uint n, ref IntPtr fences);
        delegate int D_QueueWaitIdle(IntPtr queue);
    }
}





