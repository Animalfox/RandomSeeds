using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace AnimalfoxRandomSeeds;

internal static class NativeHook
{
    private const int StolenBytes = 16;
    private const int TrampolineBytes = 32;
    private static bool nativeLoaded;

    public static void Install()
    {
        LoadNative();
        SelfTest();
    }

    public static IntPtr Detour(MethodInfo original, MethodInfo replacement)
    {
        if (RuntimeInformation.ProcessArchitecture != Architecture.Arm64)
        {
            throw new InvalidOperationException("Animalfox Random Seeds hooks require ARM64.");
        }

        RuntimeHelpers.PrepareMethod(original.MethodHandle);
        RuntimeHelpers.PrepareMethod(replacement.MethodHandle);
        IntPtr source = CodePointer(original);
        IntPtr dest = CodePointer(replacement);
        EnsureStealable(original, source);

        byte[] stolen = new byte[StolenBytes];
        Marshal.Copy(source, stolen, 0, StolenBytes);

        IntPtr trampoline = RandomSeedsAllocExec(TrampolineBytes);
        if (trampoline == IntPtr.Zero)
        {
            throw new InvalidOperationException($"Animalfox Random Seeds could not allocate a trampoline for {original.Name}.");
        }

        byte[] trampolineBytes = new byte[TrampolineBytes];
        stolen.CopyTo(trampolineBytes, 0);
        WriteAbsJump(trampolineBytes, 16, source + StolenBytes);
        RandomSeedsPatch(trampoline, trampolineBytes, TrampolineBytes);

        byte[] stub = new byte[StolenBytes];
        WriteAbsJump(stub, 0, dest);
        RandomSeedsPatch(source, stub, StolenBytes);
        return trampoline;
    }

    public static T GetTrampoline<T>(IntPtr trampoline) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(trampoline);

    public static bool IsPatched(MethodInfo method)
    {
        RuntimeHelpers.PrepareMethod(method.MethodHandle);
        IntPtr source = CodePointer(method);
        return unchecked((uint)Marshal.ReadInt32(source)) == 0x58000050;
    }

    public static unsafe IntPtr Addr(object? obj)
    {
        if (obj == null)
        {
            return IntPtr.Zero;
        }

        TypedReference reference = __makeref(obj);
        return **(IntPtr**)(&reference);
    }

    public static unsafe T? FromAddr<T>(IntPtr ptr) where T : class
    {
        if (ptr == IntPtr.Zero)
        {
            return null;
        }

        T obj = null!;
        TypedReference reference = __makeref(obj);
        **(IntPtr**)(&reference) = ptr;
        return obj;
    }

    private static void LoadNative()
    {
        if (nativeLoaded)
        {
            return;
        }

        string directory = Path.GetDirectoryName(typeof(NativeHook).Assembly.Location)
            ?? throw new InvalidOperationException("Animalfox Random Seeds assembly path is missing.");
        string path = Path.Combine(directory, "libRandomSeedsHook.dylib");
        NativeLibrary.Load(path);
        NativeLibrary.SetDllImportResolver(typeof(NativeHook).Assembly, ResolveNative);
        nativeLoaded = true;
    }

    private static IntPtr ResolveNative(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (libraryName != "RandomSeedsHook")
        {
            return IntPtr.Zero;
        }

        string directory = Path.GetDirectoryName(assembly.Location)
            ?? throw new InvalidOperationException("Animalfox Random Seeds assembly path is missing.");
        return NativeLibrary.Load(Path.Combine(directory, "libRandomSeedsHook.dylib"));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Canary(int value) => value + 1;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int CanaryWrap(int value) => CanaryTramp!(value) + 10;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int CanaryFn(int value);

    private static CanaryFn? CanaryTramp;

    private static void SelfTest()
    {
        MethodInfo original = typeof(NativeHook).GetMethod(nameof(Canary), BindingFlags.NonPublic | BindingFlags.Static)!;
        MethodInfo replacement = typeof(NativeHook).GetMethod(nameof(CanaryWrap), BindingFlags.NonPublic | BindingFlags.Static)!;
        CanaryTramp = GetTrampoline<CanaryFn>(Detour(original, replacement));
        int result = Canary(5);
        if (result != 16)
        {
            throw new InvalidOperationException($"Animalfox Random Seeds native hook self-test failed: {result}.");
        }
    }

    private static IntPtr CodePointer(MethodInfo method)
    {
        IntPtr handle = method.MethodHandle.Value;
        foreach (int offset in new[] { 24, 16 })
        {
            IntPtr slot = Marshal.ReadIntPtr(handle + offset);
            if (IsNativeBody(slot))
            {
                return slot;
            }
        }

        IntPtr functionPointer = method.MethodHandle.GetFunctionPointer();
        if (IsNativeBody(functionPointer))
        {
            return functionPointer;
        }

        throw new InvalidOperationException($"Animalfox Random Seeds could not find native code for {method.DeclaringType?.Name}.{method.Name}.");
    }

    private static bool IsNativeBody(IntPtr slot)
    {
        if (!LooksLikePointer(slot))
        {
            return false;
        }

        uint insn = unchecked((uint)Marshal.ReadInt32(slot));
        return insn != 0x5802000B;
    }

    private static bool LooksLikePointer(IntPtr value)
    {
        long address = value.ToInt64();
        return address > 0x100000000 && address < 0x800000000000;
    }

    private static void EnsureStealable(MethodInfo method, IntPtr source)
    {
        for (int offset = 0; offset < StolenBytes; offset += 4)
        {
            uint insn = unchecked((uint)Marshal.ReadInt32(source + offset));
            if (IsPcRelative(insn))
            {
                throw new InvalidOperationException($"Animalfox Random Seeds cannot hook {method.DeclaringType?.Name}.{method.Name}: PC-relative instruction {insn:X8}.");
            }
        }
    }

    private static bool IsPcRelative(uint insn)
    {
        uint op = insn >> 26;
        if (op is 0b000101 or 0b100101)
        {
            return true;
        }

        if (((insn >> 24) & 0b11111) == 0b10000)
        {
            return true;
        }

        return ((insn >> 24) & 0b111111) == 0b011000;
    }

    private static void WriteAbsJump(byte[] buffer, int offset, IntPtr target)
    {
        BitConverter.GetBytes(0x58000050u).CopyTo(buffer, offset);
        BitConverter.GetBytes(0xD61F0200u).CopyTo(buffer, offset + 4);
        BitConverter.GetBytes(target.ToInt64()).CopyTo(buffer, offset + 8);
    }

    [DllImport("RandomSeedsHook", EntryPoint = "random_seeds_patch")]
    private static extern int RandomSeedsPatch(IntPtr src, byte[] stub, uint len);

    [DllImport("RandomSeedsHook", EntryPoint = "random_seeds_alloc_exec")]
    private static extern IntPtr RandomSeedsAllocExec(uint len);
}
