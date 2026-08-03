using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeneticPong
{
	internal class GeneticControl
	{

		public void EvaluateCandidate(Habitat habitat, byte[] programGenome)
		{
			habitat.ClearEnvironmentState();

			// Copy the candidate's code into the habitat program space
			habitat.LoadProgram(programGenome);

			CPU cpu = new CPU();
			cpu.Reset();

			// Simulate 300 frames of gameplay (approx 5 seconds of game time)
			for (int frame = 0; frame < 300; frame++)
			{
				// 1. Inject player input for this specific frame context
				// (e.g., habitat.WriteMemory(Habitat.InputOffset + 1, GetSimulatedInput());)

				// 2. Execute the program until it hits its cycle budget or halts
				int cyclesExecuted = 0;
				while (cyclesExecuted < Habitat.CyclesPerFrame && !cpu.IsHalted)
				{
					// ExecuteOneInstruction parses the opcode at cpu.RIP, mutates registers/RAM
					int cycles = cpu.ExecuteOneInstruction(habitat);
					cyclesExecuted += cycles;
				}

				// 3. VSYNC hit! The environment takes control back from the program
				habitat.TriggerNativeVsync(ref cpu);
			}
		}

		public void GenerateGenome()
		{
			// Example instantiation for an upcoming evolutionary run:
			Random rand = new Random();

			// Seeding generation 0
			List<byte[]> population = new List<byte[]>();
			for (int i = 0; i < 500; i++)
			{
				population.Add(GenomeManager.GenerateRandomGenome(rand));
			}

			// ... Run Fitness Tests to locate top survivors ...
			byte[] bestParentA = population[0];
			byte[] bestParentB = population[1];

			// Breeding the next generation with a 2% mutation rate per byte
			List<byte[]> nextGeneration = new List<byte[]>();
			for (int i = 0; i < 500; i++)
			{
				byte[] child = GenomeManager.CreateChild(bestParentA, bestParentB, 0.02, rand);
				nextGeneration.Add(child);
			}

		}



	}
}
