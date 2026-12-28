// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;

namespace RevitLookup.Architecture.Tests.Descriptors;

/// <summary>
///     Represents an instruction of a compiled method.
/// </summary>
/// <param name="OpCode">The operation.</param>
/// <param name="Token">The metadata token of the operand, or zero if the operand isn't a token.</param>
internal readonly record struct MethodInstruction(OpCode OpCode, int Token)
{
    /// <summary>
    ///     The first byte of an operation code that has two bytes.
    /// </summary>
    private const byte LongCodePrefix = 0xFE;

    private static readonly Dictionary<ushort, OpCode> OperationCodes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(static field => (OpCode)field.GetValue(obj: null)!)
        .ToDictionary(static code => (ushort)code.Value);

    /// <summary>
    ///     Reads the instructions of a method.
    /// </summary>
    /// <param name="body">The bytes of the method.</param>
    public static List<MethodInstruction> ReadAll(BlobReader body)
    {
        var instructions = new List<MethodInstruction>();
        while (body.RemainingBytes > 0)
        {
            ushort value = body.ReadByte();
            if (value == LongCodePrefix)
            {
                value = (ushort)(value << 8 | body.ReadByte());
            }

            var code = OperationCodes[value];
            instructions.Add(new MethodInstruction(code, ReadToken(ref body, code.OperandType)));
        }

        return instructions;
    }

    /// <summary>
    ///     Reads the operand and returns it if it's a token.
    /// </summary>
    private static int ReadToken(ref BlobReader body, OperandType operandType)
    {
        switch (operandType)
        {
            case OperandType.InlineField or OperandType.InlineMethod or OperandType.InlineSig or OperandType.InlineString or OperandType.InlineTok or OperandType.InlineType:
                return body.ReadInt32();
            case OperandType.InlineSwitch:
                var branchCount = body.ReadInt32();
                body.Offset += branchCount * sizeof(int);
                return 0;
            default:
                body.Offset += GetSize(operandType);
                return 0;
        }
    }

    private static int GetSize(OperandType operandType)
    {
        return operandType switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => sizeof(byte),
            OperandType.InlineVar => sizeof(short),
            OperandType.InlineBrTarget or OperandType.InlineI or OperandType.ShortInlineR => sizeof(int),
            OperandType.InlineI8 or OperandType.InlineR => sizeof(long),
            _ => throw new ArgumentOutOfRangeException(nameof(operandType), operandType, message: null)
        };
    }
}
