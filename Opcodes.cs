using System;
using System.Collections.Generic;

namespace GeneticPong
{
	internal static class Opcodes
	{
		public const byte NOP = 0x90;
		public const byte HLT = 0xF4;
		public const byte MOV_RM_R = 0x89; // MOV r/m64, r64
		public const byte MOV_R_RM = 0x8B; // MOV r64, r/m64
		public const byte ADD = 0x01;
		public const byte CMP = 0x3D;
		public const byte JZ = 0x74;
		public const byte JMP = 0xEB;

		public const byte SHL = 0xD3; // SHL r/m64, CL (or custom reg variant)
		public const byte SHR = 0xD1; // SHR r/m64
		public const byte IMUL = 0x0F; // Two-byte opcode escape prefix (0x0F 0xAF) or custom flat mapping
		public const byte IDIV = 0xF7; // IDIV r/m64
		public const byte SQRT = 0x0F; // Custom flat token mapping for our ISA subset: 0x51

		// For simplicity and keeping your genetic packing cleaner, let's map them to explicit single bytes:
		public const byte OP_SHL = 0xD3;
		public const byte OP_SHR = 0xD2;
		public const byte OP_IMUL = 0xAF;
		public const byte OP_IDIV = 0xF7;
		public const byte OP_SQRT = 0x51;

		public const byte MOV_R_IMM32 = 0xB8; // MOV r64, imm32 (Sign-extended to 64-bit)

		public const byte OP_AND = 0x21; // AND r/m64, r64
		public const byte OP_OR = 0x09; // OR r/m64, r64
		public const byte OP_XOR = 0x31; // XOR r/m64, r64

		// Flat array for fast uniform indexing during genome generation
		public static readonly byte[] All = new byte[]
		{
			NOP, HLT, MOV_RM_R, MOV_R_RM, ADD, CMP, JZ, JMP,
			OP_SHL, OP_SHR, OP_IMUL, OP_IDIV, OP_SQRT, MOV_R_IMM32,
			OP_AND, OP_OR, OP_XOR
		};

		/// <summary>
		/// Maps an opcode byte to the exact number of parameter/argument bytes it consumes.
		/// This ensures the genome builder advances its packing index accurately.
		/// </summary>
		public static int GetParameterLength(byte opcode)
		{
			return opcode switch
			{
				MOV_RM_R => 1,
				MOV_R_RM => 1,
				ADD => 1,
				OP_SHL => 1,
				OP_SHR => 1,
				OP_IMUL => 1,
				OP_IDIV => 1,
				OP_SQRT => 1,
				JZ => 1,
				JMP => 1,
				MOV_R_IMM32 => 5,
				CMP => 4,

				OP_AND => 1, // Consumes 1 ModR/M byte
				OP_OR => 1, // Consumes 1 ModR/M byte
				OP_XOR => 1, // Consumes 1 ModR/M byte
				_ => 0
			};
		}
	}
}
