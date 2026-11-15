// ILReader: decodes a raw IL byte stream into a list of instructions (offset, opcode, raw operand).
//
// Nothing is resolved here: tokens stay numeric and branch targets stay absolute byte offsets. MethodRenderer turns
// them into readable, build-independent text (names instead of tokens, instruction indexes instead of offsets), and
// Naming uses the same decoded stream to find which user method references which compiler-generated member.

using System.Buffers.Binary;
using System.Reflection.Emit;

namespace IlCompare;

/// <summary>One decoded IL instruction. Only the operand field that matches <see cref="OpCode.OperandType"/> is set.</summary>
internal sealed class Instruction
{
    public int Offset;            // byte offset of the opcode inside the method body
    public OpCode Op;
    public long Int;              // ShortInlineI, InlineI, InlineI8, InlineVar, ShortInlineVar
    public double Real;           // ShortInlineR, InlineR (the bit pattern is kept in Int as well, for exact output)
    public int Token;             // InlineMethod, InlineField, InlineType, InlineTok, InlineString, InlineSig
    public int Target;            // InlineBrTarget, ShortInlineBrTarget: absolute byte offset of the target
    public int[]? SwitchTargets;  // InlineSwitch: absolute byte offsets of every case target
}

internal static class ILReader
{
    /// <summary>Decodes every instruction of <paramref name="il"/>.</summary>
    public static List<Instruction> Decode(ReadOnlySpan<byte> il)
    {
        var list = new List<Instruction>();
        int pos = 0;
        while (pos < il.Length)
        {
            var ins = new Instruction { Offset = pos };
            ins.Op = OpCodeTable.Read(il, ref pos);
            switch (ins.Op.OperandType)
            {
                case OperandType.InlineNone:
                    break;
                case OperandType.ShortInlineBrTarget:
                {
                    sbyte rel = unchecked((sbyte)il[pos]);
                    pos += 1;
                    ins.Target = pos + rel; // relative to the start of the next instruction
                    break;
                }
                case OperandType.InlineBrTarget:
                {
                    int rel = BinaryPrimitives.ReadInt32LittleEndian(il[pos..]);
                    pos += 4;
                    ins.Target = pos + rel;
                    break;
                }
                case OperandType.ShortInlineI:
                    // ldc.i4.s takes a signed byte; unaligned. takes an unsigned one.
                    ins.Int = ins.Op.Value == OpCodes.Ldc_I4_S.Value ? unchecked((sbyte)il[pos]) : il[pos];
                    pos += 1;
                    break;
                case OperandType.ShortInlineVar:
                    ins.Int = il[pos];
                    pos += 1;
                    break;
                case OperandType.InlineVar:
                    ins.Int = BinaryPrimitives.ReadUInt16LittleEndian(il[pos..]);
                    pos += 2;
                    break;
                case OperandType.InlineI:
                    ins.Int = BinaryPrimitives.ReadInt32LittleEndian(il[pos..]);
                    pos += 4;
                    break;
                case OperandType.InlineI8:
                    ins.Int = BinaryPrimitives.ReadInt64LittleEndian(il[pos..]);
                    pos += 8;
                    break;
                case OperandType.ShortInlineR:
                {
                    int bits = BinaryPrimitives.ReadInt32LittleEndian(il[pos..]);
                    ins.Int = bits;
                    ins.Real = BitConverter.Int32BitsToSingle(bits);
                    pos += 4;
                    break;
                }
                case OperandType.InlineR:
                {
                    long bits = BinaryPrimitives.ReadInt64LittleEndian(il[pos..]);
                    ins.Int = bits;
                    ins.Real = BitConverter.Int64BitsToDouble(bits);
                    pos += 8;
                    break;
                }
                case OperandType.InlineSwitch:
                {
                    int count = BinaryPrimitives.ReadInt32LittleEndian(il[pos..]);
                    pos += 4;
                    int baseOffset = pos + 4 * count; // case offsets are relative to the end of the switch
                    var targets = new int[count];
                    for (int i = 0; i < count; i++)
                        targets[i] = baseOffset + BinaryPrimitives.ReadInt32LittleEndian(il[(pos + 4 * i)..]);
                    pos = baseOffset;
                    ins.SwitchTargets = targets;
                    break;
                }
                default:
                    // InlineMethod, InlineField, InlineType, InlineTok, InlineString, InlineSig: a 4-byte token.
                    ins.Token = BinaryPrimitives.ReadInt32LittleEndian(il[pos..]);
                    pos += 4;
                    break;
            }
            list.Add(ins);
        }
        return list;
    }

    /// <summary>True when the instruction's operand is a metadata token.</summary>
    public static bool HasToken(Instruction ins) => ins.Op.OperandType is OperandType.InlineMethod or OperandType.InlineField
        or OperandType.InlineType or OperandType.InlineTok or OperandType.InlineString or OperandType.InlineSig;
}
