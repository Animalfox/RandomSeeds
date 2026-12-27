using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace AnimalfoxRandomSeeds;

internal static class NativeHook
{
    private const int Arm64StolenBytes = 16;
    private const int Arm64TrampolineBytes = 32;

    public static void Install()
    {
        NativeMemory.Init();
        SelfTest();
    }

    public static IntPtr Detour(MethodInfo original, MethodInfo replacement)
    {
        RuntimeHelpers.PrepareMethod(original.MethodHandle);
        RuntimeHelpers.PrepareMethod(replacement.MethodHandle);
        IntPtr source = CodePointer(original);
        IntPtr dest = CodePointer(replacement);
        return RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.Arm64 => DetourArm64(original, source, dest),
            Architecture.X64 => DetourX64(source, dest),
            _ => throw new InvalidOperationException($"Animalfox Random Seeds hooks do not support {RuntimeInformation.ProcessArchitecture}."),
        };
    }

    public static T GetTrampoline<T>(IntPtr trampoline) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(trampoline);

    public static bool IsPatched(MethodInfo method)
    {
        RuntimeHelpers.PrepareMethod(method.MethodHandle);
        IntPtr source = CodePointer(method);
        if (RuntimeInformation.ProcessArchitecture == Architecture.X64)
        {
            return NativeX64.IsAbsJump(source);
        }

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

    private static IntPtr DetourArm64(MethodInfo original, IntPtr source, IntPtr dest)
    {
        EnsureStealableArm64(original, source);

        byte[] stolen = new byte[Arm64StolenBytes];
        Marshal.Copy(source, stolen, 0, Arm64StolenBytes);

        IntPtr trampoline = NativeMemory.AllocExec(Arm64TrampolineBytes, source);
        byte[] trampolineBytes = new byte[Arm64TrampolineBytes];
        stolen.CopyTo(trampolineBytes, 0);
        WriteArm64AbsJump(trampolineBytes, 16, source + Arm64StolenBytes);
        NativeMemory.Patch(trampoline, trampolineBytes);

        byte[] stub = new byte[Arm64StolenBytes];
        WriteArm64AbsJump(stub, 0, dest);
        NativeMemory.Patch(source, stub);
        return trampoline;
    }

    private static IntPtr DetourX64(IntPtr source, IntPtr dest)
    {
        int stolen = NativeX64.StealLength(source);
        IntPtr trampoline = NativeMemory.AllocExec(stolen + 32, source);
        byte[] trampolineBytes = NativeX64.BuildTrampoline(source, stolen, trampoline);
        NativeMemory.Patch(trampoline, trampolineBytes);

        byte[] stub = new byte[NativeX64.AbsJumpBytes];
        NativeX64.WriteAbsJump(stub, 0, dest);
        NativeMemory.Patch(source, stub);
        return trampoline;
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
        IntPtr stub = method.MethodHandle.GetFunctionPointer();
        foreach (int offset in new[] { 24, 16 })
        {
            IntPtr slot = Marshal.ReadIntPtr(handle + offset);
            if (slot != stub && IsNativeBody(slot))
            {
                return slot;
            }
        }

        if (IsNativeBody(stub) && !IsRuntimeStub(stub))
        {
            return stub;
        }

        throw new InvalidOperationException($"Animalfox Random Seeds could not find native code for {method.DeclaringType?.Name}.{method.Name}.");
    }

    private static bool IsNativeBody(IntPtr slot)
    {
        if (!LooksLikePointer(slot))
        {
            return false;
        }

        return !IsRuntimeStub(slot);
    }

    private static bool IsRuntimeStub(IntPtr slot)
    {
        if (RuntimeInformation.ProcessArchitecture == Architecture.X64)
        {
            return NativeX64.IsFunctionStub(slot);
        }

        uint insn = unchecked((uint)Marshal.ReadInt32(slot));
        return insn == 0x5802000B;
    }

    private static bool LooksLikePointer(IntPtr value)
    {
        long address = value.ToInt64();
        return address > 0x10000 && address < 0x800000000000;
    }

    private static void EnsureStealableArm64(MethodInfo method, IntPtr source)
    {
        for (int offset = 0; offset < Arm64StolenBytes; offset += 4)
        {
            uint insn = unchecked((uint)Marshal.ReadInt32(source + offset));
            if (IsPcRelativeArm64(insn))
            {
                throw new InvalidOperationException($"Animalfox Random Seeds cannot hook {method.DeclaringType?.Name}.{method.Name}: PC-relative instruction {insn:X8}.");
            }
        }
    }

    private static bool IsPcRelativeArm64(uint insn)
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

    private static void WriteArm64AbsJump(byte[] buffer, int offset, IntPtr target)
    {
        BitConverter.GetBytes(0x58000050u).CopyTo(buffer, offset);
        BitConverter.GetBytes(0xD61F0200u).CopyTo(buffer, offset + 4);
        BitConverter.GetBytes(target.ToInt64()).CopyTo(buffer, offset + 8);
    }
}
