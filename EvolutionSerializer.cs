using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GeneticPong
{
	internal static class EvolutionSerializer
	{
		private const string SaveFileName = "top_genomes_snapshot.bin";

		/// <summary>
		/// Saves the entire current generation population to a flat binary file.
		/// </summary>
		public static void SavePopulation(List<byte[]> population, int currentGeneration)
		{
			try
			{
				using (BinaryWriter writer = new BinaryWriter(File.Open(SaveFileName, FileMode.Create, FileAccess.Write)))
				{
					// 1. Write the metadata header (Current Generation and Population Count)
					writer.Write(currentGeneration);
					writer.Write(population.Count);

					// 2. Write each individual genome
					foreach (byte[] genome in population)
					{
						// Write the size first since our genomes have dynamic lengths!
						writer.Write(genome.Length);
						writer.Write(genome);
					}
				}
				//System.Diagnostics.Debug.WriteLine($"[SNAPSHOT] Successfully saved {population.Count} genomes at Gen {currentGeneration} to disk.");
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[SNAPSHOT ERROR] Failed to save population: {ex.Message}");
			}
		}

		/// <summary>
		/// Loads a saved population snapshot from disk if it exists.
		/// </summary>
		public static (List<byte[]> population, int generation) LoadPopulation()
		{
			List<byte[]> population = new List<byte[]>();
			int generation = 0;

			if (!File.Exists(SaveFileName))
			{
				System.Diagnostics.Debug.WriteLine("[SNAPSHOT] No saved snapshot found. Starting fresh.");
				return (population, 0);
			}

			try
			{
				using (BinaryReader reader = new BinaryReader(File.Open(SaveFileName, FileMode.Open, FileAccess.Read)))
				{
					generation = reader.ReadInt32();
					int count = reader.ReadInt32();

					for (int i = 0; i < count; i++)
					{
						int genomeLength = reader.ReadInt32();
						byte[] genome = reader.ReadBytes(genomeLength);
						population.Add(genome);
					}
				}
				System.Diagnostics.Debug.WriteLine($"[SNAPSHOT] Successfully resumed from disk snapshot! Loaded {population.Count} genomes at Gen {generation}.");
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[SNAPSHOT ERROR] Snapshot file corrupted or unreadable: {ex.Message}. Starting fresh.");
				return (new List<byte[]>(), 0);
			}

			return (population, generation);
		}
	}
}
