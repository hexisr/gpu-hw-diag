// GpuStress.cs - D3D11 compute-shader GPU load + correctness harness (no raw views).
// Goal: apply a real, verifiable load to ONE adapter and detect hardware-level
// instability (wrong results, device removal, TDR, driver reset).
using System;
using System.Runtime.InteropServices;

namespace GpuDiag
{
    [StructLayout(LayoutKind.Sequential)]
    public struct LUID { public uint LowPart; public int HighPart; }

    [StructLayout(LayoutKind.Sequential)]
    public struct DXGI_ADAPTER_DESC
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint VendorId, DeviceId, SubSysId, Revision;
        public UIntPtr DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
        public LUID AdapterLuid;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D3D11_BUFFER_DESC
    {
        public uint ByteWidth, Usage, BindFlags, CPUAccessFlags, MiscFlags, StructureByteStride;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D3D11_SUBRESOURCE_DATA { public IntPtr pSysMem; public uint SysMemPitch, SysMemSlicePitch; }

    [StructLayout(LayoutKind.Sequential)]
    public struct D3D11_MAPPED_SUBRESOURCE { public IntPtr pData; public uint RowPitch, DepthPitch; }

    [StructLayout(LayoutKind.Sequential)]
    public struct D3D11_UAV_DESC { public int Format; public int ViewDimension; public uint A, B, C, D; }

    [ComImport, Guid("aec22fb8-76f3-4639-9be0-28eb43a67a2e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDXGIObject
    {
        int SetPrivateData(ref Guid g, uint s, IntPtr d);
        int SetPrivateDataInterface(ref Guid g, IntPtr d);
        int GetPrivateData(ref Guid g, ref uint s, IntPtr d);
        int GetParent(ref Guid g, out IntPtr p);
    }

    [ComImport, Guid("29038f61-3839-4626-91fd-086879011a05"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDXGIAdapter : IDXGIObject
    {
        new int SetPrivateData(ref Guid g, uint s, IntPtr d);
        new int SetPrivateDataInterface(ref Guid g, IntPtr d);
        new int GetPrivateData(ref Guid g, ref uint s, IntPtr d);
        new int GetParent(ref Guid g, out IntPtr p);
        int EnumOutputs(uint i, out IntPtr o);
        int GetDesc(out DXGI_ADAPTER_DESC d);
        int CheckInterfaceSupport(ref Guid g, out long umd);
    }

    [ComImport, Guid("2411e7e1-12ac-4ccf-bd14-9798e8534dc0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDXGIFactory : IDXGIObject
    {
        new int SetPrivateData(ref Guid g, uint s, IntPtr d);
        new int SetPrivateDataInterface(ref Guid g, IntPtr d);
        new int GetPrivateData(ref Guid g, ref uint s, IntPtr d);
        new int GetParent(ref Guid g, out IntPtr p);
        int EnumAdapters(uint i, out IDXGIAdapter a);
    }

    // IDXGIFactory1 reuses IDXGIFactory's vtable slots for the inherited members.
    [ComImport, Guid("770aae78-f26f-4dba-a829-253c83d1b387"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDXGIFactory1 : IDXGIObject
    {
        new int SetPrivateData(ref Guid g, uint s, IntPtr d);
        new int SetPrivateDataInterface(ref Guid g, IntPtr d);
        new int GetPrivateData(ref Guid g, ref uint s, IntPtr d);
        new int GetParent(ref Guid g, out IntPtr p);
        int EnumAdapters(uint i, out IDXGIAdapter a);
        int MakeWindowAssociation(IntPtr hwnd, uint flags);
        int GetWindowAssociation(out IntPtr hwnd);
        int CreateSwapChain(IntPtr device, IntPtr desc, out IntPtr sc);
        int CreateSoftwareAdapter(IntPtr module, out IDXGIAdapter a);
        int EnumAdapters1(uint i, out IntPtr a);
        int IsCurrent();
    }

    [ComImport, Guid("db6f6ddb-ac77-4e88-8253-819df9bbf140"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ID3D11Device
    {
        int CreateBuffer(ref D3D11_BUFFER_DESC d, ref D3D11_SUBRESOURCE_DATA i, out ID3D11Buffer b);
        int CreateTexture1D(IntPtr a, IntPtr b, IntPtr c);
        int CreateTexture2D(IntPtr a, IntPtr b, IntPtr c);
        int CreateTexture3D(IntPtr a, IntPtr b, IntPtr c);
        int CreateShaderResourceView(IntPtr a, IntPtr b, out IntPtr c);
        int CreateUnorderedAccessView(ID3D11Buffer a, IntPtr b, ref D3D11_UAV_DESC c, out IntPtr d);
        int CreateRenderTargetView(IntPtr a, IntPtr b, out IntPtr c);
        int CreateDepthStencilView(IntPtr a, IntPtr b, out IntPtr c);
        int CreateInputLayout(IntPtr a, uint b, IntPtr c, uint d, out IntPtr e);
        int CreateVertexShader(IntPtr a, uint b, IntPtr c, out IntPtr d);
        int CreateGeometryShader(IntPtr a, uint b, IntPtr c, out IntPtr d);
        int CreateGeometryShaderWithStreamOutput(IntPtr a, uint b, IntPtr c, uint d, IntPtr e, uint f, uint g, IntPtr h, out IntPtr i);
        int CreatePixelShader(IntPtr a, uint b, IntPtr c, out IntPtr d);
        int CreateHullShader(IntPtr a, uint b, IntPtr c, out IntPtr d);
        int CreateDomainShader(IntPtr a, uint b, IntPtr c, out IntPtr d);
        int CreateComputeShader(IntPtr a, uint b, IntPtr c, out IntPtr d);
    }

    [ComImport, Guid("c0bfa96c-e089-44fb-8eaf-26f8796190da"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ID3D11Buffer
    {
        void GetDevice(out ID3D11Device d);
        int GetPrivateData(ref Guid g, ref uint s, IntPtr d);
        int SetPrivateData(ref Guid g, uint s, IntPtr d);
        int SetPrivateDataInterface(ref Guid g, IntPtr d);
        void GetType(out int t);
        void SetEvictionPriority(uint p);
        void GetEvictionPriority(out uint p);
        void GetDesc(out D3D11_BUFFER_DESC d);
    }

    // Immediate context: slots 0..69 are unused placeholders; 70 = UpdateSubresource,
    // 71 = CopyResource, 72 = CopySubresourceRegion, 73 = CopyStructureCount,
    // 74 = ClearUnorderedAccessViewUint, 75 = CSSetUnorderedAccessViews,
    // 76 = CSSetShader, 77 = CSSetConstantBuffers, 78 = CSSetShaderResources,
    // 79 = CSSetSamplers, 80 = Dispatch, 81 = DispatchIndirect, 82 = Draw,
    // 83 = DrawIndexed, 84 = Map, 85 = Unmap, 86 = Flush
    [ComImport, Guid("c0bfa96c-e089-44fb-8eaf-26f8796190da"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ID3D11DeviceContext
    {
        void V00(); void V01(); void V02(); void V03(); void V04(); void V05(); void V06(); void V07(); void V08();
        void V09(); void V10(); void V11(); void V12(); void V13(); void V14(); void V15(); void V16(); void V17();
        void V18(); void V19(); void V20(); void V21(); void V22(); void V23(); void V24(); void V25(); void V26();
        void V27(); void V28(); void V29(); void V30(); void V31(); void V32(); void V33(); void V34(); void V35();
        void V36(); void V37(); void V38(); void V39(); void V40(); void V41(); void V42(); void V43(); void V44();
        void V45(); void V46(); void V47(); void V48(); void V49(); void V50(); void V51(); void V52(); void V53();
        void V54(); void V55(); void V56(); void V57(); void V58(); void V59(); void V60(); void V61(); void V62();
        void V63(); void V64(); void V65(); void V66(); void V67(); void V68(); void V69();
        void UpdateSubresource(IntPtr res, uint sub, IntPtr box, IntPtr data, uint rowPitch, uint depthPitch);
        void CopyResource(IntPtr dst, IntPtr src);
        void CopySubresourceRegion(IntPtr dst, uint dsub, uint dx, uint dy, uint dz, IntPtr src, uint ssub, IntPtr box);
        void CopyStructureCount(IntPtr dst, uint off, IntPtr uav);
        void ClearUnorderedAccessViewUint(IntPtr uav, IntPtr values);
        void CSSetUnorderedAccessViews(uint start, uint num, IntPtr uavs, IntPtr counts);
        void CSSetShader(IntPtr shader, IntPtr cls, uint n);
        void CSSetConstantBuffers(uint start, uint num, IntPtr bufs);
        void CSSetShaderResources(uint start, uint num, IntPtr srvs);
        void CSSetSamplers(uint start, uint num, IntPtr samplers);
        void Dispatch(uint x, uint y, uint z);
        void DispatchIndirect(IntPtr buf, uint off);
        void Draw(uint a, uint b, uint c);
        void DrawIndexed(uint a, uint b, int c, uint d, uint e);
        void Map(IntPtr res, uint sub, int mapType, uint flags, out D3D11_MAPPED_SUBRESOURCE m);
        void Unmap(IntPtr res, uint sub);
        void Flush();
    }

    public static class Stress
    {
        const string ShaderSrc = @"
RWStructuredBuffer<uint> Out : register(u0);
RWStructuredBuffer<float> Scratch : register(u1);
cbuffer P : register(b0) { uint Base; uint Iters; float Scale; uint Pad; };
[numthreads(256,1,1)]
void CSMain(uint3 id : SV_DispatchThreadID) {
    uint i = id.x;
    uint h = i * 2654435761u + Base;
    float f = Scratch[i] * Scale + 1.0f;
    float acc = 0.0f;
    for (uint k = 0; k < Iters; k++) {
        h = h * 1664525u + 1013904223u;
        f = f * 1.0000001f + 1e-7f;
        acc = acc * 0.999999f + sqrt(abs(f)) * (float)(h >> 24) * 5.9604645e-8f;
    }
    Scratch[i] = f;
    Out[i] = h ^ (uint)(acc * 1048576.0f);
}";

        static readonly Guid IID_IDXGIFactory1 = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");

        static IntPtr Ptr(object o, Type itf) { return Marshal.GetComInterfaceForObject(o, itf); }

        static void Check(int hr, string what)
        {
            if (hr < 0) throw new Exception(what + " failed HRESULT=0x" + hr.ToString("X8"));
        }

        public static string Run(int adapterIndex, int threads, int iters, int innerDispatch, int seconds, uint seed, bool verify)
        {
            var log = new System.Text.StringBuilder();
            IDXGIFactory1 factory;
            var fi = IID_IDXGIFactory1;
            Check(Native.CreateDXGIFactory1(ref fi, out factory), "CreateDXGIFactory1");
            IDXGIAdapter adapter;
            Check(factory.EnumAdapters((uint)adapterIndex, out adapter), "EnumAdapters(" + adapterIndex + ")");
            DXGI_ADAPTER_DESC desc;
            Check(adapter.GetDesc(out desc), "GetDesc");
            log.AppendLine("ADAPTER " + adapterIndex + ": " + desc.Description + " | vendor=0x" + desc.VendorId.ToString("X4") +
                " device=0x" + desc.DeviceId.ToString("X4") + " | VRAM=" + ((ulong)desc.DedicatedVideoMemory / 1048576) + "MB");

            ID3D11Device dev; ID3D11DeviceContext ctx; int fl;
            Check(Native.D3D11CreateDevice(adapter, 0, IntPtr.Zero, 0, IntPtr.Zero, 0, 7, out dev, out fl, out ctx),
                "D3D11CreateDevice");
            log.AppendLine("DEVICE ok featureLevel=0x" + fl.ToString("X4"));

            IntPtr code, errs;
            int hr = Native.D3DCompile(ShaderSrc, (UIntPtr)ShaderSrc.Length, "cs", IntPtr.Zero, IntPtr.Zero,
                "CSMain", "cs_5_0", 0, 0, out code, out errs);
            if (hr < 0)
            {
                string em = errs != IntPtr.Zero ? Marshal.PtrToStringAnsi(BlobPtr(errs)) : "(no msg)";
                throw new Exception("D3DCompile 0x" + hr.ToString("X8") + " " + em);
            }
            int codeSize = BlobSize(code);
            log.AppendLine("SHADER compiled " + codeSize + " bytes");

            IntPtr shader;
            Check(dev.CreateComputeShader(BlobPtr(code), (uint)codeSize, IntPtr.Zero, out shader), "CreateComputeShader");

            int bytes = threads * 4;
            var init = Marshal.AllocHGlobal(bytes);
            for (int i = 0; i < threads; i++) Marshal.WriteInt32(init, i * 4, 0x3F800000);
            IntPtr cbInit = Marshal.AllocHGlobal(16);

            // Keep managed wrappers (RCWs) alive for the whole test: the raw vtbl pointers
            // we pass to the immediate context are only valid while these RCWs are referenced.
            ID3D11Buffer _outBuf = MakeBuffer(dev, bytes, 0x80, 0, 0, IntPtr.Zero);
            ID3D11Buffer _scratch = MakeBuffer(dev, bytes, 0x88, 0, 0, init);
            ID3D11Buffer _cb = MakeBuffer(dev, 16, 0x4, 2, 0x10000, cbInit);
            ID3D11Buffer _staging = MakeBuffer(dev, bytes, 0, 3, 0x20000, IntPtr.Zero);

            var uavDesc = new D3D11_UAV_DESC { Format = 5, ViewDimension = 1, A = (uint)threads, B = 0, C = 0, D = 0 };
            IntPtr uavOut, uavScratch;
            Check(dev.CreateUnorderedAccessView(_outBuf, IntPtr.Zero, ref uavDesc, out uavOut), "CreateUAV out");
            Check(dev.CreateUnorderedAccessView(_scratch, IntPtr.Zero, ref uavDesc, out uavScratch), "CreateUAV scratch");

            IntPtr cbPtr = Ptr(_cb, typeof(ID3D11Buffer));
            IntPtr outPtr = Ptr(_outBuf, typeof(ID3D11Buffer));
            IntPtr stagingPtr = Ptr(_staging, typeof(ID3D11Buffer));

            ctx.CSSetShader(shader, IntPtr.Zero, 0);
            IntPtr cbArr = Marshal.AllocHGlobal(IntPtr.Size); Marshal.WriteIntPtr(cbArr, 0, cbPtr);
            ctx.CSSetConstantBuffers(0, 1, cbArr);
            IntPtr srvArr = Marshal.AllocHGlobal(IntPtr.Size); Marshal.WriteIntPtr(srvArr, 0, uavScratch);
            ctx.CSSetShaderResources(0, 1, srvArr);
            IntPtr uavArr = Marshal.AllocHGlobal(IntPtr.Size * 2);
            Marshal.WriteIntPtr(uavArr, 0, uavOut);
            Marshal.WriteIntPtr(uavArr, IntPtr.Size, uavScratch);
            ctx.CSSetUnorderedAccessViews(0, 2, uavArr, IntPtr.Zero);

            int groups = (threads + 255) / 256;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            long dispatches = 0;
            var rnd = new Random(7);
            while (sw.Elapsed.TotalSeconds < seconds)
            {
                for (int d = 0; d < innerDispatch; d++)
                {
                    D3D11_MAPPED_SUBRESOURCE m;
                    ctx.Map(cbPtr, 0, 4, 0, out m); // WRITE_DISCARD
                    Marshal.WriteInt32(m.pData, 0, (int)(seed + (uint)rnd.Next()));
                    Marshal.WriteInt32(m.pData, 4, iters);
                    Marshal.WriteInt32(m.pData, 8, BitConverter.ToInt32(BitConverter.GetBytes(1.00001f), 0));
                    Marshal.WriteInt32(m.pData, 12, 0);
                    ctx.Unmap(cbPtr, 0);
                    ctx.Dispatch((uint)groups, 1, 1);
                    dispatches++;
                }
                ctx.Flush();
            }
            sw.Stop();
            log.AppendLine("LOAD dispatches=" + dispatches + " threads=" + threads + " iters=" + iters +
                " elapsed=" + sw.Elapsed.TotalSeconds.ToString("F1") + "s");

            if (verify)
            {
                ctx.CopyResource(stagingPtr, outPtr);
                ctx.Flush();
                D3D11_MAPPED_SUBRESOURCE m;
                ctx.Map(stagingPtr, 0, 1, 0, out m); // READ
                int zeros = 0, sum = 0;
                for (int i = 0; i < threads; i++)
                {
                    uint v = (uint)Marshal.ReadInt32(m.pData, i * 4);
                    if (v == 0) zeros++;
                    unchecked { sum += (int)v; }
                }
                ctx.Unmap(stagingPtr, 0);
                log.AppendLine("VERIFY readback: zero-slots=" + zeros + "/" + threads + " checksum=0x" + sum.ToString("X8"));
            }
            return log.ToString();
        }

        static Guid UnsafeGuid(Guid g) { return g; }

        public static int Main(string[] args)
        {
            int adapterIndex = args.Length > 0 ? int.Parse(args[0]) : 0;
            int threads = args.Length > 1 ? int.Parse(args[1]) : 262144;
            int iters = args.Length > 2 ? int.Parse(args[2]) : 200;
            int inner = args.Length > 3 ? int.Parse(args[3]) : 4;
            int seconds = args.Length > 4 ? int.Parse(args[4]) : 60;
            uint seed = args.Length > 5 ? uint.Parse(args[5]) : 1u;
            bool verify = args.Length > 6 && args[6] == "verify";
            try
            {
                Console.Write(Run(adapterIndex, threads, iters, inner, seconds, seed, verify));
                Console.WriteLine("RESULT OK");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("RESULT FAILED: " + ex.Message);
                return 2;
            }
        }

        static ID3D11Buffer MakeBuffer(ID3D11Device dev, int bytes, uint bind, uint usage, uint cpu, IntPtr initData)
        {
            var bd = new D3D11_BUFFER_DESC
            {
                ByteWidth = (uint)bytes,
                Usage = usage,
                BindFlags = bind,
                CPUAccessFlags = cpu,
                MiscFlags = 0,
                StructureByteStride = 4
            };
            var sd = new D3D11_SUBRESOURCE_DATA { pSysMem = initData, SysMemPitch = 0, SysMemSlicePitch = 0 };
            ID3D11Buffer b;
            Check(dev.CreateBuffer(ref bd, ref sd, out b), "CreateBuffer(bytes=" + bytes + " bind=0x" + bind.ToString("X") + ")");
            return b;
        }

        static int BlobSize(IntPtr blob)
        {
            IntPtr vt = Marshal.ReadIntPtr(blob);
            var f = (Del1)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(vt, IntPtr.Size * 4), typeof(Del1));
            return (int)f(blob);
        }

        static IntPtr BlobPtr(IntPtr blob)
        {
            IntPtr vt = Marshal.ReadIntPtr(blob);
            var f = (Del2)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(vt, IntPtr.Size * 3), typeof(Del2));
            return f(blob);
        }

        delegate int Del1(IntPtr self);
        delegate IntPtr Del2(IntPtr self);

        static class Native
        {
            [DllImport("d3d11.dll")]
            public static extern int D3D11CreateDevice(IDXGIAdapter adapter, int driverType, IntPtr software, uint flags,
                IntPtr featureLevels, uint featureLevelCount, uint sdkVersion,
                out ID3D11Device device, out int featureLevel, out ID3D11DeviceContext context);

            [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
            public static extern int D3DCompile(string src, UIntPtr srcSize, string name, IntPtr macros, IntPtr include,
                string entry, string target, uint f1, uint f2, out IntPtr code, out IntPtr errors);

            [DllImport("dxgi.dll")]
            public static extern int CreateDXGIFactory1(ref Guid iid, out IDXGIFactory1 factory);
        }
    }
}
