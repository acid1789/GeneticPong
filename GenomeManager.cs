using System;
using System.Collections.Generic;

namespace GeneticPong
{
	internal static class GenomeManager
	{
		// Define reasonable, soft structural bounds for the evolution engine
		private const int MinGenomeSize = 12; // Enough room for a few basic operations
		private const int MaxGenomeSize = Habitat.ProgramSize;

		/// <summary>
		/// Generates a randomized starting binary block with a small, dynamic initial size.
		/// </summary>
		public static byte[] GenerateRandomGenome(Random random)
		{
			// Start small (e.g., between 16 and 64 bytes) instead of filling the max memory cap.
			// This ensures early generations execute incredibly fast.
			int targetLength = random.Next(16, 65);
			List<byte> stream = new List<byte>();

			while (stream.Count < targetLength)
			{
				byte opcode = Opcodes.All[random.Next(Opcodes.All.Length)];
				stream.Add(opcode);

				int paramBytes = Opcodes.GetParameterLength(opcode);
				for (int p = 0; p < paramBytes; p++)
				{
					stream.Add((byte)random.Next(256));
				}
			}

			return stream.ToArray();
		}

		/// <summary>
		/// Breeds a child with dynamic length matching, block crossover, and size mutations.
		/// </summary>
		public static byte[] CreateChild(byte[] parentA, byte[] parentB, double mutationRate, Random random)
		{
			// 1. Single-Point Crossover with variable lengths
			// Instead of a rigid chunk swap, we pick a random split point relative to each parent.
			int cutA = random.Next(1, parentA.Length);
			int cutB = random.Next(1, parentB.Length);

			List<byte> childStream = new List<byte>(cutA + (parentB.Length - cutB));

			// Assemble the child from Parent A's head and Parent B's tail
			for (int i = 0; i < cutA; i++) childStream.Add(parentA[i]);
			for (int i = cutB; i < parentB.Length; i++) childStream.Add(parentB[i]);

			// 2. Structural Mutation Phase (Grow, Shrink, or Modify)
			double mutationTypeRoll = random.NextDouble();

			if (mutationTypeRoll < 0.1)
			{
				// --- SHRINK MUTATION (10% chance) ---
				// Forcefully excise a small block of instructions to trim bloat
				if (childStream.Count > MinGenomeSize)
				{
					int shrinkSize = random.Next(1, Math.Min(9, childStream.Count - MinGenomeSize));
					int removeIndex = random.Next(0, childStream.Count - shrinkSize);
					childStream.RemoveRange(removeIndex, shrinkSize);
				}
			}
			else if (mutationTypeRoll < 0.15)
			{
				// --- GROW MUTATION (5% chance) ---
				// Inject a brand new, randomly generated instruction block mid-sequence
				if (childStream.Count < MaxGenomeSize)
				{
					byte opcode = Opcodes.All[random.Next(Opcodes.All.Length)];
					int insertIndex = random.Next(0, childStream.Count);

					childStream.Insert(insertIndex, opcode);
					int paramBytes = Opcodes.GetParameterLength(opcode);
					for (int p = 0; p < paramBytes; p++)
					{
						if (childStream.Count < MaxGenomeSize)
						{
							childStream.Insert(insertIndex + 1 + p, (byte)random.Next(256));
						}
					}
				}
			}
			else
			{
				// --- STANDARD POINT MUTATION (85% chance) ---
				// In-place alterations (bit-flips and substitutions) preserving current length
				for (int i = 0; i < childStream.Count; i++)
				{
					if (random.NextDouble() < mutationRate)
					{
						if (random.NextDouble() < 0.3)
						{
							childStream[i] ^= (byte)(1 << random.Next(8)); // Bit Flip
						}
						else
						{
							childStream[i] = (random.NextDouble() < 0.5)
								? Opcodes.All[random.Next(Opcodes.All.Length)]
								: (byte)random.Next(256);
						}
					}
				}
			}

			// Enforce hard architectural boundaries
			if (childStream.Count < MinGenomeSize) return parentA; // Fallback to parent if broken
			if (childStream.Count > MaxGenomeSize) childStream.RemoveRange(MaxGenomeSize, childStream.Count - MaxGenomeSize);

			return childStream.ToArray();
		}
	}
}
