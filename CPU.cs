using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeneticPong
{
	internal class CPU
	{
		public ulong RAX; public ulong RBX; public ulong RCX; public ulong RDX;
		public ulong RSI; public ulong RDI; public ulong RBP; public ulong RSP;
		public ulong R8; public ulong R9; public ulong R10; public ulong R11;
		public ulong R12; public ulong R13; public ulong R14; public ulong R15;

		public long RIP;    // Instruction Pointer (Indexes directly into ProgramSpace)
		public uint RFLAGS;  // Status flags
		public bool IsHalted;
		public bool IsCrashed;
		internal enum X64Register : byte
		{
			RAX = 0, RCX = 1, RDX = 2, RBX = 3,
			RSP = 4, RBP = 5, RSI = 6, RDI = 7,
			R8 = 8, R9 = 9, R10 = 10, R11 = 11,
			R12 = 12, R13 = 13, R14 = 14, R15 = 15
		}

		internal ref struct ModRM
		{
			public byte Mod; // Bits 6-7: Addressing mode
			public byte Reg; // Bits 3-5: Source/Destination register index
			public byte RM;  // Bits 0-2: Destination register or memory pointer index

			public ModRM(byte rawByte)
			{
				Mod = (byte)((rawByte >> 6) & 0x03);
				Reg = (byte)((rawByte >> 3) & 0x07);
				RM = (byte)(rawByte & 0x07);
			}
		}

		private static readonly Random _hardwareNoiseRand = new Random();

		private ulong NextRandomUlong()
		{
			// Generate two random 32-bit chunks and stitch them together bitwise
			ulong highPart = (ulong)_hardwareNoiseRand.Next();
			ulong lowPart = (ulong)_hardwareNoiseRand.Next();

			ulong result = (highPart << 32) | lowPart;

			// Safety Fallback: Ensure it's not exactly 0 so the program always 
			// has a non-zero constant seed to start calculating with
			return result == 0 ? 0xFFFFFFFFFFFFFFFF : result;
		}

		public void Reset()
		{
			RAX = NextRandomUlong();
			RBX = NextRandomUlong();
			RCX = NextRandomUlong();
			RDX = NextRandomUlong();

			RSI = RDI = RBP = RSP = 0;
			R8 = R9 = R10 = R11 = R12 = R13 = R14 = R15 = 0;
			RIP = 0;
			RFLAGS = 0;
			IsHalted = false;
			IsCrashed = false;
		}

		public bool IsRunning() => !IsHalted && !IsCrashed;

		/// <summary>
		/// Helper to safely get or set register values by their numerical x64 binary index.
		/// This stays incredibly fast by passing the state via a reference pointer.
		/// </summary>
		public ulong GetRegisterValue(byte registerIndex)
		{
			return (X64Register)(registerIndex & 0x0F) switch
			{
				X64Register.RAX => RAX,
				X64Register.RCX => RCX,
				X64Register.RDX => RDX,
				X64Register.RBX => RBX,
				X64Register.RSP => RSP,
				X64Register.RBP => RBP,
				X64Register.RSI => RSI,
				X64Register.RDI => RDI,
				X64Register.R8 => R8,
				X64Register.R9 => R9,
				X64Register.R10 => R10,
				X64Register.R11 => R11,
				X64Register.R12 => R12,
				X64Register.R13 => R13, // truncated representation
				X64Register.R14 => R14,
				X64Register.R15 => R15,
				_ => 0
			};
		}

		public void SetRegisterValue(byte registerIndex, ulong value)
		{
			switch ((X64Register)(registerIndex & 0x0F))
			{
				case X64Register.RAX: RAX = value; break;
				case X64Register.RCX: RCX = value; break;
				case X64Register.RDX: RDX = value; break;
				case X64Register.RBX: RBX = value; break;
				case X64Register.RSP: RSP = value; break;
				case X64Register.RBP: RBP = value; break;
				case X64Register.RSI: RSI = value; break;
				case X64Register.RDI: RDI = value; break;
				case X64Register.R8: R8 = value; break;
				case X64Register.R9: R9 = value; break;
				case X64Register.R10: R10 = value; break;
				case X64Register.R11: R11 = value; break;
				case X64Register.R12: R12 = value; break;
				case X64Register.R13: R13 = value; break;
				case X64Register.R14: R14 = value; break;
				case X64Register.R15: R15 = value; break;
			}
		}

		public int ExecuteOneInstruction(Habitat habitat)
		{
			if (!IsRunning()) 
				return 0;

			long faultLocationRip = RIP;

			try
			{
				if (RIP < 0 || RIP >= habitat.ActiveProgramSize)
				{
					IsCrashed = true;
					return 1; // Crash penalty for out-of-bounds instruction pointer
				}

				// Fetch primary opcode byte from non-addressable program space
				byte opcode = habitat.FetchInstructionByte(RIP);
				RIP++;

				int cycles = ProcessOpcode(opcode, habitat);
				return cycles;
			}
			catch (Exception ex)
			{
				// Set crash flags to halt the current candidate run safely
				IsCrashed = true;

				// Surface a comprehensive diagnostic trace to the Visual Studio Output Window
				Debug.WriteLine("----------------------------------------------------------------");
				Debug.WriteLine($"[CRITICAL HARDWARE EXCEPTION TRAPPED]");
				Debug.WriteLine($"Exception Type: {ex.GetType().Name}");
				Debug.WriteLine($"Message: {ex.Message}");
				Debug.WriteLine($"Faulting RIP Location: 0x{faultLocationRip:X4} (Offset: {faultLocationRip})");
				Debug.WriteLine($"Processor Dump -> RAX: {RAX}, RBX: {RBX}, RCX: {RCX}, RDX: {RDX}");
				Debug.WriteLine($"Target Stack Trace:\n{ex.StackTrace}");
				Debug.WriteLine("----------------------------------------------------------------");

				// Re-throw if you want it to completely halt the application for a deep breakpoint debug,
				// or return 0 if you prefer the GA to skip this candidate and keep running.
				throw;
			}
		}

		int ProcessOpcode(byte opcode, Habitat habitat)
		{
			switch (opcode)
			{
				case Opcodes.NOP: // NOP
					return 1; // Pure pipeline skip

				case Opcodes.HLT: // HLT
					IsHalted = true;
					return 2;

				case Opcodes.MOV_RM_R: // 0x89: MOV r/m64, r64 (Store 64-bit Register to Memory/Register)
					{
						byte modRmByte = habitat.FetchInstructionByte(RIP++);
						ModRM modRm = new ModRM(modRmByte);
						ulong sourceValue = GetRegisterValue(modRm.Reg);

						if (modRm.Mod == 0x03) // Register-to-Register (Stays 64-bit)
						{
							SetRegisterValue(modRm.RM, sourceValue);
							return 2;
						}
						else // True 64-bit Memory Store!
						{
							// Mask and bound the target base address safely into RAM limits
							int targetAddress = (int)(GetRegisterValue(modRm.RM) % (ulong)Habitat.TotalAddressableMemory);

							// Write all 8 bytes sequentially using little-endian ordering
							for (int i = 0; i < 8; i++)
							{
								// Compute wrapped index so memory operations wrap around cleanly instead of crashing
								int wrappedAddress = (targetAddress + i) % Habitat.TotalAddressableMemory;

								// Extract each 8-bit slice via bit-shifting and force-cast to byte
								byte byteValue = (byte)(sourceValue >> (i * 8));

								habitat.WriteMemory(wrappedAddress, byteValue);
							}
							return 6; // Multi-byte memory bus write penalty
						}
					}

				case Opcodes.MOV_R_RM: // 0x8B: MOV r64, r/m64 (Load 64-bit Memory/Register into Register)
					{
						byte modRmByte = habitat.FetchInstructionByte(RIP++);
						ModRM modRm = new ModRM(modRmByte);
						ulong finalValue = 0;

						if (modRm.Mod == 0x03)
						{
							finalValue = GetRegisterValue(modRm.RM);
							return 2;
						}
						else // True 64-bit Memory Load!
						{
							int targetAddress = (int)(GetRegisterValue(modRm.RM) % (ulong)Habitat.TotalAddressableMemory);

							// Assemble 8 sequential memory bytes back into a unified 64-bit unsigned integer
							for (int i = 0; i < 8; i++)
							{
								int wrappedAddress = (targetAddress + i) % Habitat.TotalAddressableMemory;
								ulong memoryByte = habitat.ReadMemory(wrappedAddress);

								// Shift the byte up to its correct 64-bit lane position and bitwise-OR it in
								finalValue |= (memoryByte << (i * 8));
							}

							SetRegisterValue(modRm.Reg, finalValue);
							return 5;
						}
					}

				case Opcodes.MOV_R_IMM32:
					{
						// 1. Read the target register index byte
						byte targetRegIndex = habitat.FetchInstructionByte(RIP++);

						// 2. Read the 32-bit constant value out of the binary stream
						uint imm32 = 0;
						for (int i = 0; i < 4; i++)
						{
							imm32 |= (uint)(habitat.FetchInstructionByte(RIP++) << (i * 8));
						}

						// 3. Load the value into the register (automatically casting to 64-bit)
						SetRegisterValue(targetRegIndex, imm32);

						return 2; // Immediate loads are fast
					}

				case Opcodes.ADD: // 0x01: ADD r/m64, r64
					{
						byte modRmByte = habitat.FetchInstructionByte(RIP++);
						ModRM modRm = new ModRM(modRmByte);

						ulong src = GetRegisterValue(modRm.Reg);
						ulong dest = 0;

						int targetAddress = 0;
						if (modRm.Mod == 0x03)
						{
							dest = GetRegisterValue(modRm.RM);
						}
						else // Read 64-bit value from memory first
						{
							targetAddress = (int)(GetRegisterValue(modRm.RM) % (ulong)Habitat.TotalAddressableMemory);
							for (int i = 0; i < 8; i++)
							{
								ulong b = habitat.ReadMemory((targetAddress + i) % Habitat.TotalAddressableMemory);
								dest |= (b << (i * 8));
							}
						}

						ulong result = dest + src;

						// Set or clear Zero Flag (ZF) based on full 64-bit arithmetic result
						if (result == 0) RFLAGS |= 0x40; else RFLAGS &= ~0x40u;

						if (modRm.Mod == 0x03)
						{
							SetRegisterValue(modRm.RM, result);
							return 2;
						}
						else // Write 64-bit math result back out to memory blocks
						{
							for (int i = 0; i < 8; i++)
							{
								habitat.WriteMemory((targetAddress + i) % Habitat.TotalAddressableMemory, (byte)(result >> (i * 8)));
							}
							return 6;
						}
					}

				case Opcodes.CMP: // CMP RAX, imm32
					{
						uint imm32 = 0;
						for (int i = 0; i < 4; i++)
						{
							imm32 |= (uint)(habitat.FetchInstructionByte(RIP++) << (i * 8));
						}

						if (RAX == imm32) RFLAGS |= 0x40;
						else RFLAGS &= ~0x40u;
						return 2; // Fast immediate comparison
					}

				case Opcodes.JZ: // JZ / JE rel8
					{
						sbyte relativeOffset = (sbyte)habitat.FetchInstructionByte(RIP++);
						if ((RFLAGS & 0x40) != 0)
						{
							long newRip = RIP + relativeOffset;
							RIP = newRip;							
							return 3; // Branch taken penalty (pipeline flush simulation)
						}
						return 1; // Branch not taken is highly optimized
					}

				case Opcodes.JMP: // JMP rel8
					{
						sbyte relativeOffset = (sbyte)habitat.FetchInstructionByte(RIP++);
						long newRip = RIP + relativeOffset;
						RIP = newRip;
						return 3; // Unconditional jump always incurs a pipeline tracking penalty
					}

				case Opcodes.OP_SHL: // SHL r/m64, r64 (Shift Left)
					{
						byte modRmByte = habitat.FetchInstructionByte(RIP++);
						ModRM modRm = new ModRM(modRmByte);
						int shiftAmount = (int)(GetRegisterValue(modRm.Reg) & 0x3F); // Cap at 63 bits max for 64-bit systems

						if (modRm.Mod == 0x03)
						{
							ulong dest = GetRegisterValue(modRm.RM);
							ulong result = dest << shiftAmount;
							SetRegisterValue(modRm.RM, result);

							if (result == 0) RFLAGS |= 0x40; else RFLAGS &= ~0x40u;
							return 2;
						}
						return 1;
					}

				case Opcodes.OP_SHR: // SHR r/m64, r64 (Shift Right)
					{
						byte modRmByte = habitat.FetchInstructionByte(RIP++);
						ModRM modRm = new ModRM(modRmByte);
						int shiftAmount = (int)(GetRegisterValue(modRm.Reg) & 0x3F);

						if (modRm.Mod == 0x03)
						{
							ulong dest = GetRegisterValue(modRm.RM);
							ulong result = dest >> shiftAmount;
							SetRegisterValue(modRm.RM, result);

							if (result == 0) RFLAGS |= 0x40; else RFLAGS &= ~0x40u;
							return 2;
						}
						return 1;
					}

				case Opcodes.OP_IMUL: // IMUL r64, r/m64 (Signed Multiplication)
					{
						byte modRmByte = habitat.FetchInstructionByte(RIP++);
						ModRM modRm = new ModRM(modRmByte);

						long src = (long)GetRegisterValue(modRm.Reg);
						long dest = modRm.Mod == 0x03 ? (long)GetRegisterValue(modRm.RM) : 0;

						long result = dest * src;

						if (modRm.Mod == 0x03)
						{
							SetRegisterValue(modRm.RM, (ulong)result);
							if (result == 0) RFLAGS |= 0x40; else RFLAGS &= ~0x40u;
							return 4; // Multiplication consumes more clock cycles than addition
						}
						return 1;
					}

				case Opcodes.OP_IDIV: // IDIV r/m64 (Signed Division)
					{
						byte modRmByte = habitat.FetchInstructionByte(RIP++);
						ModRM modRm = new ModRM(modRmByte);

						long divisor = modRm.Mod == 0x03 ? (long)GetRegisterValue(modRm.RM) : 1;

						// --- HARDWARE EXCEPTION TRAP ---
						// If a mutation forces a divide by zero, trigger a modern-style CPU fault crash!
						if (divisor == 0)
						{
							IsCrashed = true;
							return 10; // High cycle penalty for hardware fault handling
						}

						long dividend = (long)RAX; // In x64, IDIV implicitly uses RAX as the dividend base
						long quotient = dividend / divisor;
						long remainder = dividend % divisor;

						RAX = (ulong)quotient;
						RDX = (ulong)remainder; // Remainder is stored implicitly in RDX

						if (RAX == 0) RFLAGS |= 0x40; else RFLAGS &= ~0x40u;
						return 12; // Division is structurally the most expensive math instruction
					}

				case Opcodes.OP_SQRT: // SQRT r64 (Square Root Calculation)
					{
						byte modRmByte = habitat.FetchInstructionByte(RIP++);
						ModRM modRm = new ModRM(modRmByte);

						// Unary mode: calculate square root of the target register's value
						ulong sourceValue = GetRegisterValue(modRm.RM);
						ulong result = (ulong)Math.Sqrt(sourceValue);

						SetRegisterValue(modRm.RM, result);

						if (result == 0) RFLAGS |= 0x40; else RFLAGS &= ~0x40u;
						return 8; // Complex mathematical extraction cycle penalty
					}

				case Opcodes.OP_AND: // 0x21: AND r/m64, r64 (Bitwise AND)
					{
						byte modRmByte = habitat.FetchInstructionByte(RIP++);
						ModRM modRm = new ModRM(modRmByte);

						ulong src = GetRegisterValue(modRm.Reg);
						ulong dest = 0;
						int targetAddress = 0;

						if (modRm.Mod == 0x03)
						{
							dest = GetRegisterValue(modRm.RM);
						}
						else // Memory pointer read variant
						{
							targetAddress = (int)(GetRegisterValue(modRm.RM) % (ulong)Habitat.TotalAddressableMemory);
							for (int i = 0; i < 8; i++)
							{
								ulong b = habitat.ReadMemory((targetAddress + i) % Habitat.TotalAddressableMemory);
								dest |= (b << (i * 8));
							}
						}

						ulong result = dest & src;

						// Update Zero Flag (ZF - Bit 6 of RFLAGS)
						if (result == 0) RFLAGS |= 0x40; else RFLAGS &= ~0x40u;

						if (modRm.Mod == 0x03)
						{
							SetRegisterValue(modRm.RM, result);
							return 2; // Fast ALU operation
						}
						else // Write 64-bit result back out to memory
						{
							for (int i = 0; i < 8; i++)
							{
								habitat.WriteMemory((targetAddress + i) % Habitat.TotalAddressableMemory, (byte)(result >> (i * 8)));
							}
							return 6; // Memory write penalty
						}
					}

				case Opcodes.OP_OR: // 0x09: OR r/m64, r64 (Bitwise OR)
					{
						byte modRmByte = habitat.FetchInstructionByte(RIP++);
						ModRM modRm = new ModRM(modRmByte);

						ulong src = GetRegisterValue(modRm.Reg);
						ulong dest = 0;
						int targetAddress = 0;

						if (modRm.Mod == 0x03)
						{
							dest = GetRegisterValue(modRm.RM);
						}
						else
						{
							targetAddress = (int)(GetRegisterValue(modRm.RM) % (ulong)Habitat.TotalAddressableMemory);
							for (int i = 0; i < 8; i++)
							{
								ulong b = habitat.ReadMemory((targetAddress + i) % Habitat.TotalAddressableMemory);
								dest |= (b << (i * 8));
							}
						}

						ulong result = dest | src;

						if (result == 0) RFLAGS |= 0x40; else RFLAGS &= ~0x40u;

						if (modRm.Mod == 0x03)
						{
							SetRegisterValue(modRm.RM, result);
							return 2;
						}
						else
						{
							for (int i = 0; i < 8; i++)
							{
								habitat.WriteMemory((targetAddress + i) % Habitat.TotalAddressableMemory, (byte)(result >> (i * 8)));
							}
							return 6;
						}
					}

				case Opcodes.OP_XOR: // 0x31: XOR r/m64, r64 (Bitwise Exclusive OR)
					{
						byte modRmByte = habitat.FetchInstructionByte(RIP++);
						ModRM modRm = new ModRM(modRmByte);

						ulong src = GetRegisterValue(modRm.Reg);
						ulong dest = 0;
						int targetAddress = 0;

						if (modRm.Mod == 0x03)
						{
							dest = GetRegisterValue(modRm.RM);
						}
						else
						{
							targetAddress = (int)(GetRegisterValue(modRm.RM) % (ulong)Habitat.TotalAddressableMemory);
							for (int i = 0; i < 8; i++)
							{
								ulong b = habitat.ReadMemory((targetAddress + i) % Habitat.TotalAddressableMemory);
								dest |= (b << (i * 8));
							}
						}

						ulong result = dest ^ src;

						if (result == 0) RFLAGS |= 0x40; else RFLAGS &= ~0x40u;

						if (modRm.Mod == 0x03)
						{
							SetRegisterValue(modRm.RM, result);
							return 2;
						}
						else
						{
							for (int i = 0; i < 8; i++)
							{
								habitat.WriteMemory((targetAddress + i) % Habitat.TotalAddressableMemory, (byte)(result >> (i * 8)));
							}
							return 6;
						}
					}

				default:
					return 1; // Unmapped opcodes fall through immediately as minor pipeline noise
			}
		}
	}
}
