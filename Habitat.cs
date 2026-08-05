using System;
using System.Diagnostics;

namespace GeneticPong
{
	internal class Habitat
	{
		// --- Memory Map Layout (Addressable Data Space Only) ---
		public const int InputOffset = 0;
		public const int InputSize = 64;

		public const int VramOffset = InputOffset + InputSize;
		public const int VramSize = 64 * 64; // 4,096 Bytes for screen buffer

		public const int RamOffset = VramOffset + VramSize;
		public const int RamSize = 1024;     // General working RAM

		// The size of the total memory addressable by instructions via pointers
		public const int TotalAddressableMemory = InputSize + VramSize + RamSize;

		// --- Isolated Program Space ---
		public const int ProgramSize = 1024*256; // Maximum binary size of the genome

		// Hardware Data Array (Addressable by the program)
		public readonly List<byte>[] _hardwareMemory;

		// Isolated Genome Array (Completely separate firewall)
		private readonly byte[] _programGenome;
		
		public Sketchbook Sketchbook { get; private set; }

		// --- Native VSYNC Configurations ---
		public const int CyclesPerFrame = 5000;
		private const int FrameCounterRegisterOffset = 0;

		/// <summary>
		/// Exposes the isolated program memory as a ReadOnlySpan to ensure the outer 
		/// execution loop can parse instructions, but nothing can mutate it during a run.
		/// </summary>
		public ReadOnlySpan<byte> ProgramSpace => _programGenome.AsSpan();

		public int ActiveProgramSize { get; private set; }

		public Habitat()
		{
			_hardwareMemory = new List<byte>[TotalAddressableMemory];
			for (int i = 0; i < TotalAddressableMemory; i++)
			{
				_hardwareMemory[i] = new List<byte> { 0 }; // Initialize with a default value of 0
			}
			_programGenome = new byte[ProgramSize];
			Sketchbook = new Sketchbook();
		}

		/// <summary>
		/// Safely loads a new evolved candidate genome into the isolated program execution space.
		/// </summary>
		public void LoadProgram(ReadOnlySpan<byte> newGenome)
		{
			ActiveProgramSize = Math.Min(newGenome.Length, ProgramSize);

			// Wipe old binary code entirely
			Array.Clear(_programGenome, 0, ProgramSize);

			// Flash the new binary sequence into place
			newGenome.Slice(0, ActiveProgramSize).CopyTo(_programGenome);
		}

		public void TriggerNativeVsync(ref CPU cpu)
		{
			byte FrameCounter = ReadMemory(InputOffset + FrameCounterRegisterOffset);			
			WriteMemory(InputOffset + FrameCounterRegisterOffset, ++FrameCounter);
			ClearRamWriteHistory();
			cpu.IsHalted = false;
		}

		/// <summary>
		/// Reads a byte from the instruction pipeline. Used exclusively by the decoder.
		/// </summary>
		public byte FetchInstructionByte(long rip)
		{			
			return _programGenome[rip];
		}

		/// <summary>
		/// General data retrieval. Validates boundaries across addressable memory spaces.
		/// </summary>
		public byte ReadMemory(int address)
		{
			if (address < 0 || address >= TotalAddressableMemory) return 0;
			return _hardwareMemory[address].Last();
		}

		/// <summary>
		/// General data modification. The program physically cannot input an address 
		/// that overwrites its own structural genome.
		/// </summary>
		public void WriteMemory(int address, byte value)
		{
			if (address < 0 || address >= TotalAddressableMemory) return;
			_hardwareMemory[address].Add(value);
		}

		public void ClearRamWriteHistory()
		{
			for (int i = VramOffset; i < TotalAddressableMemory; i++)
			{
				byte currentValue = _hardwareMemory[i].Last();
				_hardwareMemory[i].Clear();
				_hardwareMemory[i].Add(currentValue);
			}
		}

		public void ClearEnvironmentState()
		{
			// Wipe data structures but preserve the loaded genome array
			for (int i = 0; i < TotalAddressableMemory; i++)
			{
				_hardwareMemory[i].Clear();
				_hardwareMemory[i].Add(0); // Reset to default value	
			}
			Sketchbook.Clear();			
		}
	}
}
