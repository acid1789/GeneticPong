using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace GeneticPong
{
	// A clean data package to pass information from the background thread to your UI
	internal class GenerationReportArgs : EventArgs
	{
		public int Generation { get; set; }
		public FitnessEvaluator.FitnessScore BestScore { get; set; }
		public int BestGenomeSize { get; set; }
		public byte[] BestGenomeData { get; set; }		
	}

	internal class EvolutionEngine
	{
		private const int PopulationSize = 200;
		private const double MutationRate = 0.04;
		private List<byte[]> _population;
		private readonly Random _random;
		private readonly FitnessEvaluator _evaluator;

		private bool parallelExecutionEnabled = true;

		public event EventHandler<GenerationReportArgs>? OnGenerationComplete;

		internal struct CandidateRank
		{
			public byte[] Genome;
			public FitnessEvaluator.FitnessScore Score;

			public CandidateRank(byte[] genome, FitnessEvaluator.FitnessScore score)
			{
				Genome = genome;
				Score = score;
			}
		}

		public EvolutionEngine()
		{
			_random = new Random();
			_evaluator = new FitnessEvaluator();
			_population = new List<byte[]>();
		}

		FitnessEvaluator.FitnessScore[] MainLoop()
		{
			FitnessEvaluator.FitnessScore[] fitnessScores = new FitnessEvaluator.FitnessScore[PopulationSize];
			if (parallelExecutionEnabled)
			{
				// --- MULTI-THREADING SAFETY GOVERNOR ---
				// We instantiate an option block to manually restrict the thread pool size.
				ParallelOptions options = new ParallelOptions
				{
					// Cap the execution to exactly 4 concurrent threads max (adjust as needed).
					// Setting this to 2 or 4 keeps your system stable, responsive, and cool.
					MaxDegreeOfParallelism = (Environment.ProcessorCount - 1) / 2
				};

				Parallel.For(0, PopulationSize, options, i =>
				{
					try
					{
						// Thread-local variables preserve separate execution lanes cleanly
						Habitat localHabitat = new Habitat();
						CPU localCpu = new CPU();

						fitnessScores[i] = _evaluator.Evaluate(_population[i], localHabitat, localCpu);
					}
					catch (Exception threadEx)
					{
						// This catches framework-level errors (like an indexing bug inside your memory buffers)
						lock (Console.Out) // Prevent thread output text interleaving
						{
							Debug.WriteLine($"!!! [GENETIC ENGINE PIPELINE ERROR] Candidate Index: {i} !!!");
							Debug.WriteLine($"Message: {threadEx.Message}");
							Debug.WriteLine($"Location: {threadEx.TargetSite}");
						}

						// Fail-safe default score so the engine can skip the corrupted worker path
						fitnessScores[i] = new FitnessEvaluator.FitnessScore
						{
							canRender = false,
							fitness = 0.0,
							visualPresence = 0.0,
							boundedEnvelope = 0.0,
							activeErasure = 0.0,
							shapeMovement = 0.0,
							shapes = 0.0,
							compactClustering = 0.0,
							alphaNumeric = 0.0,
							memoryDispersion = 0.0,
							executionVitality = 0.0,
							ramAsciiScore = 0.0
						};
					}
				});
			}
			else
			{
				for (int i = 0; i < PopulationSize; i++)
				{
					Habitat localHabitat = new Habitat();
					CPU localCpu = new CPU();

					fitnessScores[i] = _evaluator.Evaluate(_population[i], localHabitat, localCpu);
				}
			}
			return fitnessScores;
		}

		public void RunEvolution(int totalGenerationsToRun)
		{
			var (loadedPopulation, startingGeneration) = EvolutionSerializer.LoadPopulation();

			if (loadedPopulation.Count > 0)
			{
				_population = loadedPopulation;
			}
			else
			{
				for (int i = 0; i < PopulationSize; i++)
				{
					_population.Add(GenomeManager.GenerateRandomGenome(_random));
				}
			}

			int endGeneration = startingGeneration + totalGenerationsToRun;

			for (int gen = startingGeneration; gen < endGeneration; gen++)
			{
				FitnessEvaluator.FitnessScore[] fitnessScores = MainLoop();

				List<CandidateRank> rankedPopulation = new List<CandidateRank>(PopulationSize);
				for (int i = 0; i < PopulationSize; i++)
				{
					rankedPopulation.Add(new CandidateRank(_population[i], fitnessScores[i]));
				}

				rankedPopulation = rankedPopulation.OrderByDescending(x => x.Score.fitness).ToList();

				OnGenerationComplete?.Invoke(this, new GenerationReportArgs
				{
					Generation = gen,
					BestScore = rankedPopulation[0].Score,
					BestGenomeSize = rankedPopulation[0].Genome.Length,
					BestGenomeData = rankedPopulation[0].Genome
				});

				EvolutionSerializer.SavePopulation(_population, gen + 1);

				List<byte[]> nextGeneration = new List<byte[]>();

				// --- STEP 1: INCREASE ELITISM CLONING ---
				// Directly preserve the top 5% of the population into the next generation
				// without modification to ensure your superstar genome never accidentally mutates away.
				int elitismCount = PopulationSize / 20;
				for (int i = 0; i < elitismCount; i++)
				{
					nextGeneration.Add((byte[])rankedPopulation[i].Genome.Clone());
				}

				// --- STEP 2: PRE-CALCULATE PROPORTIONAL WEIGHTS ---
				// We build a cumulative probability wheel. An individual's slice size
				// on this wheel matches their proportion of the total population fitness.
				double totalFitnessSum = rankedPopulation.Sum(c => c.Score.fitness);
				double[] cumulativeProportions = new double[PopulationSize];

				if (totalFitnessSum > 0)
				{
					double runningSum = 0;
					for (int i = 0; i < PopulationSize; i++)
					{
						runningSum += rankedPopulation[i].Score.fitness;
						cumulativeProportions[i] = runningSum / totalFitnessSum;
					}
				}

				// --- STEP 3: REPRODUCTION LOOP ---
				while (nextGeneration.Count < PopulationSize)
				{
					// Spin the wheel to select parents based on score scale
					byte[] parentA = ProportionalSelect(rankedPopulation, cumulativeProportions);
					byte[] parentB = ProportionalSelect(rankedPopulation, cumulativeProportions);

					byte[] child = GenomeManager.CreateChild(parentA, parentB, MutationRate, _random);
					nextGeneration.Add(child);
				}

				_population = nextGeneration;
			}
		}

		/// <summary>
		/// Selects a parent genome where selection probability is directly 
		/// proportional to fitness score performance.
		/// </summary>
		private byte[] ProportionalSelect(List<CandidateRank> rankedPop, double[] cumulativeProportions)
		{
			// Anti-stall fallback: if the whole population scored 0, pick a top elite individual
			if (cumulativeProportions[0] == 0)
			{
				return rankedPop[_random.Next(PopulationSize / 20)].Genome;
			}

			double roll = _random.NextDouble();

			// Binary search down the cumulative tracking array to find who won the spin
			for (int i = 0; i < PopulationSize; i++)
			{
				if (roll <= cumulativeProportions[i])
				{
					// Structural validation guard against empty mutations
					if (rankedPop[i].Genome != null && rankedPop[i].Genome.Length > 0)
					{
						return rankedPop[i].Genome;
					}
					break;
				}
			}

			return rankedPop[0].Genome; // Ultimate champion fallback
		}
	}
}
