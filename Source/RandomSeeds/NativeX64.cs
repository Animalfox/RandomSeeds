using System.Runtime.InteropServices;

namespace AnimalfoxRandomSeeds;

internal static class NativeX64
{
    public const int AbsJumpBytes = 14;
    private const int MaxInstructionBytes = 15;

    public static int StealLength(IntPtr source)
    {
        List<byte> code = [];
        int stolen = 0;
        while (stolen < AbsJumpBytes)
        {
            while (code.Count < stolen + MaxInstructionBytes)
            {
                code.Add(Marshal.ReadByte(source, code.Count));
            }

            int length = InstructionLength([.. code], stolen);
            if (length <= 0)
            {
                throw new InvalidOperationException("Animalfox Random Seeds cannot measure an x64 method for a hook.");
            }

            stolen += length;
        }

        return stolen;
    }

    public static byte[] BuildTrampoline(IntPtr source, int stolen, IntPtr trampoline)
    {
        byte[] original = Read(source, stolen);
        List<X64Instruction> instructions = DecodeAll(original);
        int[] newOffsets = new int[instructions.Count];
        int emittedLength = 0;
        for (int i = 0; i < instructions.Count; i++)
        {
            newOffsets[i] = emittedLength;
            emittedLength += ExpandedLength(original, instructions[i]);
        }

        List<byte> emitted = [];
        for (int i = 0; i < instructions.Count; i++)
        {
            X64Instruction instruction = instructions[i];
            long oldIp = source.ToInt64() + instruction.Offset;
            long newIp = trampoline.ToInt64() + newOffsets[i];
            emitted.AddRange(Relocate(
                original,
                instruction,
                oldIp,
                newIp,
                source.ToInt64(),
                instructions,
                newOffsets,
                trampoline.ToInt64()));
        }

        byte[] jump = new byte[AbsJumpBytes];
        WriteAbsJump(jump, 0, source + stolen);
        emitted.AddRange(jump);
        return [.. emitted];
    }

    public static void WriteAbsJump(byte[] buffer, int offset, IntPtr target)
    {
        buffer[offset] = 0xFF;
        buffer[offset + 1] = 0x25;
        buffer[offset + 2] = 0;
        buffer[offset + 3] = 0;
        buffer[offset + 4] = 0;
        buffer[offset + 5] = 0;
        BitConverter.GetBytes(target.ToInt64()).CopyTo(buffer, offset + 6);
    }

    public static bool IsAbsJump(IntPtr source)
    {
        byte[] code = Read(source, 6);
        return code[0] == 0xFF && code[1] == 0x25 && code[2] == 0 && code[3] == 0 && code[4] == 0 && code[5] == 0;
    }

    public static bool IsFunctionStub(IntPtr source)
    {
        byte[] code = Read(source, 6);
        return code[0] == 0xFF && code[1] == 0x25 && (code[2] | code[3] | code[4] | code[5]) != 0;
    }

    private static List<X64Instruction> DecodeAll(byte[] code)
    {
        List<X64Instruction> instructions = [];
        int offset = 0;
        while (offset < code.Length)
        {
            int length = InstructionLength(code, offset);
            if (length <= 0 || offset + length > code.Length)
            {
                throw new InvalidOperationException("Animalfox Random Seeds cannot decode an x64 method for a hook.");
            }

            instructions.Add(new X64Instruction(offset, length));
            offset += length;
        }

        return instructions;
    }

    private static int ExpandedLength(byte[] code, X64Instruction instruction)
    {
        if (!TryRel8(code, instruction, out byte opcode))
        {
            return instruction.Length;
        }

        if (opcode is >= 0xE0 and <= 0xE3)
        {
            return instruction.Length;
        }

        return opcode == 0xEB ? 5 : 6;
    }

    private static byte[] Relocate(
        byte[] code,
        X64Instruction instruction,
        long oldIp,
        long newIp,
        long stolenStart,
        List<X64Instruction> instructions,
        int[] newOffsets,
        long trampoline)
    {
        byte[] insn = new byte[instruction.Length];
        Array.Copy(code, instruction.Offset, insn, 0, instruction.Length);
        int index = 0;
        bool operand16 = false;
        bool address32 = false;
        bool rexW = false;
        SkipPrefixes(insn, ref index, ref operand16, ref address32, ref rexW);
        if (index >= insn.Length)
        {
            return insn;
        }

        byte opcode = insn[index++];
        bool twoByte = false;
        if (opcode == 0x0F)
        {
            if (index >= insn.Length)
            {
                return insn;
            }

            opcode = insn[index++];
            twoByte = true;
        }

        if (!twoByte && opcode is 0xE8 or 0xE9)
        {
            RelocateRel32(insn, index, oldIp, instruction.Length, newIp, stolenStart, instructions, newOffsets, trampoline);
            return insn;
        }

        if (!twoByte && (opcode == 0xEB || opcode is >= 0x70 and <= 0x7F || opcode is >= 0xE0 and <= 0xE3))
        {
            return RelocateRel8(insn, index, opcode, oldIp, instruction.Length, newIp, stolenStart, instructions, newOffsets, trampoline);
        }

        if (twoByte && opcode is >= 0x80 and <= 0x8F)
        {
            RelocateRel32(insn, index, oldIp, instruction.Length, newIp, stolenStart, instructions, newOffsets, trampoline);
            return insn;
        }

        bool hasModRm = twoByte ? TwoByteHasModRm(opcode) : OneByteHasModRm(opcode);
        if (!hasModRm || address32 || index >= insn.Length)
        {
            return insn;
        }

        byte modrm = insn[index];
        int mod = modrm >> 6;
        int rm = modrm & 7;
        int dispOffset = index + 1;
        if (rm == 4 && mod != 3)
        {
            if (dispOffset >= insn.Length)
            {
                return insn;
            }

            byte sib = insn[dispOffset];
            dispOffset++;
            if (mod == 0 && (sib & 7) == 5)
            {
                return insn;
            }
        }

        if (mod == 0 && rm == 5)
        {
            RelocateRip(insn, dispOffset, oldIp, instruction.Length, newIp);
        }

        return insn;
    }

    private static byte[] RelocateRel8(
        byte[] insn,
        int relOffset,
        byte opcode,
        long oldIp,
        int length,
        long newIp,
        long stolenStart,
        List<X64Instruction> instructions,
        int[] newOffsets,
        long trampoline)
    {
        if (opcode is >= 0xE0 and <= 0xE3)
        {
            throw new InvalidOperationException("Animalfox Random Seeds cannot relocate an x64 loop jump.");
        }

        sbyte rel = (sbyte)insn[relOffset];
        long target = oldIp + length + rel;
        long mapped = MapTarget(target, stolenStart, instructions, newOffsets, trampoline);
        byte[] expanded = opcode == 0xEB ? new byte[5] : new byte[6];
        if (opcode == 0xEB)
        {
            expanded[0] = 0xE9;
            WriteRel32(expanded, 1, mapped - (newIp + 5));
            return expanded;
        }

        expanded[0] = 0x0F;
        expanded[1] = (byte)(0x80 + (opcode & 0x0F));
        WriteRel32(expanded, 2, mapped - (newIp + 6));
        return expanded;
    }

    private static void RelocateRel32(
        byte[] insn,
        int relOffset,
        long oldIp,
        int length,
        long newIp,
        long stolenStart,
        List<X64Instruction> instructions,
        int[] newOffsets,
        long trampoline)
    {
        int rel = BitConverter.ToInt32(insn, relOffset);
        long target = oldIp + length + rel;
        long mapped = MapTarget(target, stolenStart, instructions, newOffsets, trampoline);
        WriteRel32(insn, relOffset, mapped - (newIp + length));
    }

    private static void RelocateRip(byte[] insn, int dispOffset, long oldIp, int length, long newIp)
    {
        int disp = BitConverter.ToInt32(insn, dispOffset);
        long target = oldIp + length + disp;
        WriteRel32(insn, dispOffset, target - (newIp + length));
    }

    private static long MapTarget(
        long target,
        long stolenStart,
        List<X64Instruction> instructions,
        int[] newOffsets,
        long trampoline)
    {
        for (int i = 0; i < instructions.Count; i++)
        {
            if (target == stolenStart + instructions[i].Offset)
            {
                return trampoline + newOffsets[i];
            }
        }

        long stolenEnd = stolenStart + instructions[^1].Offset + instructions[^1].Length;
        if (target > stolenStart && target < stolenEnd)
        {
            throw new InvalidOperationException("Animalfox Random Seeds cannot relocate an x64 jump into the middle of an instruction.");
        }

        return target;
    }

    private static void WriteRel32(byte[] buffer, int offset, long value)
    {
        if (value < int.MinValue || value > int.MaxValue)
        {
            throw new InvalidOperationException("Animalfox Random Seeds x64 trampoline is too far for a relative jump.");
        }

        BitConverter.GetBytes((int)value).CopyTo(buffer, offset);
    }

    private static bool TryRel8(byte[] code, X64Instruction instruction, out byte opcode)
    {
        opcode = 0;
        int index = instruction.Offset;
        bool operand16 = false;
        bool address32 = false;
        bool rexW = false;
        SkipPrefixes(code, ref index, ref operand16, ref address32, ref rexW);
        if (index >= code.Length)
        {
            return false;
        }

        opcode = code[index];
        return opcode == 0xEB || opcode is >= 0x70 and <= 0x7F || opcode is >= 0xE0 and <= 0xE3;
    }

    private static int InstructionLength(byte[] code, int offset)
    {
        int start = offset;
        bool operand16 = false;
        bool address32 = false;
        bool rexW = false;
        int index = offset;
        SkipPrefixes(code, ref index, ref operand16, ref address32, ref rexW);
        if (index >= code.Length)
        {
            return 0;
        }

        if (code[index] is 0xC5 or 0xC4 or 0x62)
        {
            return VexLength(code, start);
        }

        byte opcode = code[index++];
        bool twoByte = false;
        bool threeByte38 = false;
        bool threeByte3A = false;
        if (opcode == 0x0F)
        {
            if (index >= code.Length)
            {
                return 0;
            }

            opcode = code[index++];
            twoByte = true;
            if (opcode is 0x38 or 0x3A)
            {
                if (index >= code.Length)
                {
                    return 0;
                }

                threeByte38 = opcode == 0x38;
                threeByte3A = opcode == 0x3A;
                opcode = code[index++];
            }
        }

        bool hasModRm = threeByte38 || threeByte3A || (twoByte ? TwoByteHasModRm(opcode) : OneByteHasModRm(opcode));
        int imm = ImmediateSize(opcode, twoByte, threeByte38, threeByte3A, operand16, rexW);
        if (hasModRm)
        {
            if (index >= code.Length)
            {
                return 0;
            }

            byte modrm = code[index++];
            int mod = modrm >> 6;
            int rm = modrm & 7;
            if (!twoByte && opcode is 0xF6 or 0xF7)
            {
                int group = (modrm >> 3) & 7;
                if (group is 0 or 1)
                {
                    imm = opcode == 0xF6 ? 1 : operand16 ? 2 : 4;
                }
            }

            if (mod != 3)
            {
                if (rm == 4)
                {
                    if (index >= code.Length)
                    {
                        return 0;
                    }

                    byte sib = code[index++];
                    if (mod == 0 && (sib & 7) == 5)
                    {
                        index += 4;
                    }
                }

                if (mod == 1)
                {
                    index += 1;
                }
                else if (mod == 2 || (mod == 0 && rm == 5))
                {
                    index += 4;
                }
            }
        }

        index += imm;
        int length = index - start;
        if (length <= 0 || length > MaxInstructionBytes)
        {
            return 0;
        }

        return length;
    }

    private static int VexLength(byte[] code, int start)
    {
        int index = start;
        while (index < code.Length && IsLegacyPrefix(code[index]))
        {
            index++;
        }

        if (index >= code.Length)
        {
            return 0;
        }

        byte lead = code[index++];
        if (lead == 0xC5)
        {
            index++;
        }
        else if (lead == 0xC4)
        {
            index += 2;
        }
        else
        {
            index += 3;
        }

        if (index >= code.Length)
        {
            return 0;
        }

        index++;
        if (index >= code.Length)
        {
            return 0;
        }

        byte modrm = code[index++];
        int mod = modrm >> 6;
        int rm = modrm & 7;
        if (mod != 3)
        {
            if (rm == 4)
            {
                if (index >= code.Length)
                {
                    return 0;
                }

                byte sib = code[index++];
                if (mod == 0 && (sib & 7) == 5)
                {
                    index += 4;
                }
            }

            if (mod == 1)
            {
                index += 1;
            }
            else if (mod == 2 || (mod == 0 && rm == 5))
            {
                index += 4;
            }
        }

        if (lead != 0xC5)
        {
            index += 1;
        }

        int length = index - start;
        return length > 0 && length <= MaxInstructionBytes ? length : 0;
    }

    private static void SkipPrefixes(byte[] code, ref int index, ref bool operand16, ref bool address32, ref bool rexW)
    {
        while (index < code.Length && IsLegacyPrefix(code[index]))
        {
            if (code[index] == 0x66)
            {
                operand16 = true;
            }

            if (code[index] == 0x67)
            {
                address32 = true;
            }

            index++;
        }

        if (index < code.Length && code[index] is >= 0x40 and <= 0x4F)
        {
            rexW = (code[index] & 0x08) != 0;
            index++;
        }
    }

    private static bool IsLegacyPrefix(byte value) =>
        value is 0xF0 or 0xF2 or 0xF3 or 0x2E or 0x3E or 0x26 or 0x64 or 0x65 or 0x36 or 0x66 or 0x67;

    private static int ImmediateSize(byte opcode, bool twoByte, bool threeByte38, bool threeByte3A, bool operand16, bool rexW)
    {
        if (threeByte3A)
        {
            return 1;
        }

        if (threeByte38)
        {
            return 0;
        }

        if (twoByte)
        {
            if (opcode is 0x70 or 0x71 or 0x72 or 0x73 or 0xA4 or 0xAC or 0xBA or 0xC2 or 0xC4 or 0xC5 or 0xC6)
            {
                return 1;
            }

            return opcode is >= 0x80 and <= 0x8F ? 4 : 0;
        }

        if (opcode is 0x04 or 0x0C or 0x14 or 0x1C or 0x24 or 0x2C or 0x34 or 0x3C
            or 0x6A or 0x6B
            or 0x80 or 0x82 or 0x83 or 0xA8
            or 0xB0 or 0xB1 or 0xB2 or 0xB3 or 0xB4 or 0xB5 or 0xB6 or 0xB7
            or 0xC0 or 0xC1 or 0xC6 or 0xCD or 0xD4 or 0xD5
            or 0xE4 or 0xE5 or 0xE6 or 0xE7)
        {
            return 1;
        }

        if (opcode is 0xC2 or 0xCA)
        {
            return 2;
        }

        if (opcode is 0x05 or 0x0D or 0x15 or 0x1D or 0x25 or 0x2D or 0x35 or 0x3D
            or 0x68 or 0x69 or 0x81 or 0xA9 or 0xC7 or 0xE8 or 0xE9)
        {
            return operand16 ? 2 : 4;
        }

        if (opcode is >= 0xB8 and <= 0xBF)
        {
            if (rexW)
            {
                return 8;
            }

            return operand16 ? 2 : 4;
        }

        if (opcode is 0xA0 or 0xA1 or 0xA2 or 0xA3)
        {
            return 8;
        }

        if (opcode is 0xC8)
        {
            return 3;
        }

        if (opcode is 0xEA or 0x9A)
        {
            return 6;
        }

        return 0;
    }

    private static bool OneByteHasModRm(byte opcode) =>
        opcode <= 0x3B && (opcode & 7) <= 3
        || opcode is 0x62 or 0x63 or 0x69 or 0x6B
        || opcode is >= 0x80 and <= 0x8F
        || opcode is 0xC0 or 0xC1 or 0xC6 or 0xC7
        || opcode is >= 0xD0 and <= 0xD3
        || opcode is >= 0xD8 and <= 0xDF
        || opcode is 0xF6 or 0xF7 or 0xFE or 0xFF;

    private static bool TwoByteHasModRm(byte opcode) =>
        opcode is not (
            0x05 or 0x06 or 0x07 or 0x08 or 0x09 or 0x0B or 0x0E
            or 0x30 or 0x31 or 0x32 or 0x33 or 0x34 or 0x35 or 0x37
            or 0x77 or 0xA0 or 0xA1 or 0xA2 or 0xA8 or 0xA9 or 0xAA
            or (>= 0xC8 and <= 0xCF));

    private static byte[] Read(IntPtr source, int len)
    {
        byte[] buffer = new byte[len];
        Marshal.Copy(source, buffer, 0, len);
        return buffer;
    }

    private readonly record struct X64Instruction(int Offset, int Length);
}
