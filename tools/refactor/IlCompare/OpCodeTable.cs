// OpCodeTable: the ECMA-335 opcode table, built once from System.Reflection.Emit.OpCodes.
//
// System.Reflection.Metadata gives us raw IL bytes but no table of operand kinds, so we reflect over the public static
// OpCode fields of System.Reflection.Emit.OpCodes (in the box with .NET) and index them by their encoded value:
//   - one-byte opcodes are 0x00..0xFF (except the 0xFE prefix),
//   - two-byte opcodes are 0xFE 0xNN.
// The OperandType of each opcode tells the IL reader how many operand bytes follow and how to render them.

using System.Reflection;
using System.Reflection.Emit;

namespace IlCompare;

internal static class OpCodeTable
{
    private static readonly OpCode?[] OneByte = new OpCode?[256];
    private static readonly OpCode?[] TwoByte = new OpCode?[256];

    static OpCodeTable()
    {
        foreach (FieldInfo field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.GetValue(null) is not OpCode op)
                continue;
            ushort value = unchecked((ushort)op.Value);
            if (op.Size == 1)
                OneByte[value & 0xFF] = op;
            else
                TwoByte[value & 0xFF] = op;
        }
    }

    /// <summary>
    /// Reads one opcode at <paramref name="pos"/> and advances past it. Throws on an unknown encoding (corrupt IL).
    /// </summary>
    public static OpCode Read(ReadOnlySpan<byte> il, ref int pos)
    {
        byte b = il[pos++];
        if (b == 0xFE)
        {
            byte b2 = il[pos++];
            return TwoByte[b2] ?? throw new InvalidDataException($"unknown two-byte opcode 0xFE 0x{b2:X2}");
        }
        return OneByte[b] ?? throw new InvalidDataException($"unknown opcode 0x{b:X2}");
    }

    /// <summary>Number of operand bytes for the opcode (switch is variable and handled by the caller).</summary>
    public static int OperandSize(OperandType type) => type switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => -1,
        _ => 4, // InlineBrTarget, InlineI, ShortInlineR, InlineField/Method/Type/Tok/String/Sig
    };
}
