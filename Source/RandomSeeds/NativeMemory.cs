using System.Reflection;
using System.Runtime.InteropServices;

namespace AnimalfoxRandomSeeds;

internal static class NativeMemory
{
    private const int ProtRead = 1;
    private const int ProtWrite = 2;
    private const int ProtExec = 4;
    private const int MapPrivate = 0x02;
    private const uint MemCommit = 0x1000;
    private const uint MemReserve = 0x2000;
    private const uint PageExecuteReadWrite = 0x40;
    private static bool initialized;
    private static bool macArmHook;

    public static void Init()
    {
        if (initialized)
        {
            return;
        }

        macArmHook = OperatingSystem.IsMacOS()
            && RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
        if (macArmHook)
        {
            LoadMacArmHook();
        }

        initialized = true;
    }

    public static void Patch(IntPtr dest, byte[] bytes)
    {
        Init();
        if (macArmHook)
        {
            if (RandomSeedsPatch(dest, bytes, (uint)bytes.Length) != 0)
            {
                throw new InvalidOperationException("Animalfox Random Seeds could not write a hook.");
            }

            return;
        }

        Write(dest, bytes);
    }

    public static IntPtr AllocExec(int len, IntPtr near)
    {
        Init();
        IntPtr allocated = macArmHook ? RandomSeedsAllocExec((uint)len) : Allocate(len, near);
        if (allocated == IntPtr.Zero)
        {
            throw new InvalidOperationException("Animalfox Random Seeds could not allocate a trampoline.");
        }

        return allocated;
    }

    private static void LoadMacArmHook()
    {
        string directory = Path.GetDirectoryName(typeof(NativeMemory).Assembly.Location)
            ?? throw new InvalidOperationException("Animalfox Random Seeds assembly path is missing.");
        NativeLibrary.Load(Path.Combine(directory, "libRandomSeedsHook.dylib"));
        NativeLibrary.SetDllImportResolver(typeof(NativeMemory).Assembly, ResolveMacArmHook);
    }

    private static IntPtr ResolveMacArmHook(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (libraryName != "RandomSeedsHook")
        {
            return IntPtr.Zero;
        }

        string directory = Path.GetDirectoryName(assembly.Location)
            ?? throw new InvalidOperationException("Animalfox Random Seeds assembly path is missing.");
        return NativeLibrary.Load(Path.Combine(directory, "libRandomSeedsHook.dylib"));
    }

    private static void Write(IntPtr dest, byte[] bytes)
    {
        if (OperatingSystem.IsWindows())
        {
            if (!VirtualProtect(dest, (UIntPtr)bytes.Length, PageExecuteReadWrite, out uint oldProtect))
            {
                throw new InvalidOperationException("Animalfox Random Seeds could not unprotect a hook.");
            }

            Marshal.Copy(bytes, 0, dest, bytes.Length);
            VirtualProtect(dest, (UIntPtr)bytes.Length, oldProtect, out _);
            FlushInstructionCache(GetCurrentProcess(), dest, (UIntPtr)bytes.Length);
            return;
        }

        long page = Environment.SystemPageSize;
        long start = dest.ToInt64() & ~(page - 1);
        long end = dest.ToInt64() + bytes.Length;
        long alignedEnd = (end + page - 1) & ~(page - 1);
        UIntPtr size = (UIntPtr)(alignedEnd - start);
        if (MProtect((IntPtr)start, size, ProtRead | ProtWrite | ProtExec) != 0)
        {
            throw new InvalidOperationException("Animalfox Random Seeds could not unprotect a hook.");
        }

        Marshal.Copy(bytes, 0, dest, bytes.Length);
    }

    private static IntPtr Allocate(int len, IntPtr near)
    {
        if (OperatingSystem.IsWindows())
        {
            IntPtr hinted = AllocWindowsNear(len, near);
            if (hinted != IntPtr.Zero)
            {
                return hinted;
            }

            return VirtualAlloc(IntPtr.Zero, (UIntPtr)len, MemCommit | MemReserve, PageExecuteReadWrite);
        }

        int flags = MapPrivate | (OperatingSystem.IsMacOS() ? 0x1000 : 0x20);
        IntPtr hintedMap = MapNear(len, near, flags);
        if (hintedMap != IntPtr.Zero)
        {
            return hintedMap;
        }

        IntPtr mapped = MMap(IntPtr.Zero, (UIntPtr)len, ProtRead | ProtWrite | ProtExec, flags, -1, IntPtr.Zero);
        return mapped == new IntPtr(-1) ? IntPtr.Zero : mapped;
    }

    private static IntPtr AllocWindowsNear(int len, IntPtr near)
    {
        if (near == IntPtr.Zero)
        {
            return IntPtr.Zero;
        }

        long origin = near.ToInt64();
        for (long delta = 0x10000; delta < 0x40000000; delta += 0x10000)
        {
            IntPtr high = VirtualAlloc((IntPtr)(origin + delta), (UIntPtr)len, MemCommit | MemReserve, PageExecuteReadWrite);
            if (high != IntPtr.Zero)
            {
                return high;
            }

            if (origin > delta)
            {
                IntPtr low = VirtualAlloc((IntPtr)(origin - delta), (UIntPtr)len, MemCommit | MemReserve, PageExecuteReadWrite);
                if (low != IntPtr.Zero)
                {
                    return low;
                }
            }
        }

        return IntPtr.Zero;
    }

    private static IntPtr MapNear(int len, IntPtr near, int flags)
    {
        if (near == IntPtr.Zero)
        {
            return IntPtr.Zero;
        }

        long origin = near.ToInt64();
        for (long delta = 0x10000; delta < 0x40000000; delta += 0x10000)
        {
            IntPtr high = MMap((IntPtr)(origin + delta), (UIntPtr)len, ProtRead | ProtWrite | ProtExec, flags, -1, IntPtr.Zero);
            if (high != IntPtr.Zero && high != new IntPtr(-1) && Distance(high, near) < 0x70000000)
            {
                return high;
            }

            if (origin > delta)
            {
                IntPtr low = MMap((IntPtr)(origin - delta), (UIntPtr)len, ProtRead | ProtWrite | ProtExec, flags, -1, IntPtr.Zero);
                if (low != IntPtr.Zero && low != new IntPtr(-1) && Distance(low, near) < 0x70000000)
                {
                    return low;
                }
            }
        }

        return IntPtr.Zero;
    }

    private static long Distance(IntPtr left, IntPtr right) =>
        Math.Abs(left.ToInt64() - right.ToInt64());

    [DllImport("RandomSeedsHook", EntryPoint = "random_seeds_patch")]
    private static extern int RandomSeedsPatch(IntPtr src, byte[] stub, uint len);

    [DllImport("RandomSeedsHook", EntryPoint = "random_seeds_alloc_exec")]
    private static extern IntPtr RandomSeedsAllocExec(uint len);

    [DllImport("kernel32", SetLastError = true)]
    private static extern bool VirtualProtect(IntPtr address, UIntPtr size, uint newProtect, out uint oldProtect);

    [DllImport("kernel32", SetLastError = true)]
    private static extern IntPtr VirtualAlloc(IntPtr address, UIntPtr size, uint allocationType, uint protect);

    [DllImport("kernel32", SetLastError = true)]
    private static extern bool FlushInstructionCache(IntPtr process, IntPtr address, UIntPtr size);

    [DllImport("kernel32")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("libc", EntryPoint = "mmap", SetLastError = true)]
    private static extern IntPtr MMap(IntPtr address, UIntPtr length, int prot, int flags, int fd, IntPtr offset);

    [DllImport("libc", EntryPoint = "mprotect", SetLastError = true)]
    private static extern int MProtect(IntPtr address, UIntPtr length, int prot);
}
