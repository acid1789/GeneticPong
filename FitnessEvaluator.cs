using System;

namespace GeneticPong
{
	internal class FitnessEvaluator
	{
		public (double score, bool canRender) Evaluate(byte[] genome, Habitat habitat, CPU cpu)
		{
			habitat.LoadProgram(genome);
			habitat.ClearEnvironmentState();
			cpu.Reset();

			double fitness = 0.0;
			int totalFrames = 100; // Track over 100 VSYNC ticks
			long totalInstructionsExecuted = 0;

			// History buffers to monitor pixel changes between frames
			byte[] lastFrameBuffer = new byte[Habitat.VramSize];
			int uniqueFramesDrawn = 0;

			// Historical tracking coordinates for movement/interaction checks
			int lastLeftY = -1;
			int lastRightY = -1;

			for (int f = 0; f < totalFrames; f++)
			{
				if (!cpu.IsRunning()) break;

				// Inject environmental velocity inputs
				sbyte p1InputVelocity = (sbyte)(f % 20 < 10 ? 2 : -2);
				sbyte p2InputVelocity = (sbyte)(f % 30 < 15 ? -2 : 2);
				habitat.WriteMemory(Habitat.InputOffset + 1, (byte)p1InputVelocity);
				habitat.WriteMemory(Habitat.InputOffset + 2, (byte)p2InputVelocity);

				// Run CPU frame cycle quota
				int remainingCycles = Habitat.CyclesPerFrame;
				while (remainingCycles > 0 && cpu.IsRunning())
				{
					int cycleCost = cpu.ExecuteOneInstruction(habitat);
					remainingCycles -= cycleCost;

					if (cycleCost > 0)
					{
						totalInstructionsExecuted++;
					}
				}

				// --- 1. EXTRACT RAW SCROLLING TIMELINE DATA ---
				int currentActivePixels = 0;
				int frameDifferences = 0;

				for (int i = 0; i < Habitat.VramSize; i++)
				{
					byte currentPixel = habitat.ReadMemory(Habitat.VramOffset + i);
					if (currentPixel != 0) currentActivePixels++;
					if (currentPixel != lastFrameBuffer[i]) frameDifferences++;
					lastFrameBuffer[i] = currentPixel;
				}

				// --- 2. EVALUATE STEPPED MODULAR FRAME CRITERIA ---

				// Criterion A: Visual Presence (Day 1 baseline)
				fitness += EvaluateVisualPresence(currentActivePixels);

				// Criterion B: Bounded Pixel Envelope (Anti-screen flooding rules)
				fitness += EvaluateBoundedEnvelope(currentActivePixels);

				// Criterion C: Compact Proximity Radius (Targeting 4-20 pixel geometry clumps)
				fitness += EvaluateCompactClustering(habitat);

				// Criterion D: Alphanumeric Contours & Glyphs (Strokes, crossings, and loops)
				fitness += EvaluateAlphanumericGlyphs(habitat);

				fitness += EvaluateShapes(habitat);

				// Criterion E: Interactive Vector Integration (Paddle tracking mechanics)
				//var (leftBonus, newLeftY) = EvaluateInputIntegration(habitat, p1InputVelocity, lastLeftY, true);
				//var (rightBonus, newRightY) = EvaluateInputIntegration(habitat, p2InputVelocity, lastRightY, false);
				//fitness += leftBonus + rightBonus;

				//lastLeftY = newLeftY;
				//lastRightY = newRightY;

				// Advance the hardware context clock
				habitat.TriggerNativeVsync(ref cpu);

				// Verify if this frame counts as a valid, bounded animation sequence
				if (frameDifferences > 0 && frameDifferences < 250)
				{
					uniqueFramesDrawn++;
				}
			}

			// --- 3. EVALUATE AGGREGATE POST-RUN CRITERIA ---

			// Criterion F: Data Dispersion (Rewards scratchpad memory reads/writes)
			fitness += EvaluateMemoryDispersion(habitat);

			// Criterion G: Execution Vitality (Rewards continuous instruction execution loops)
			fitness += EvaluateExecutionVitality(totalInstructionsExecuted);

			// Criterion H: Hardware Stability vs. Crash Traps
			fitness = ApplyStabilityModifiers(fitness, cpu);

			// Criterion I: Continuous Dynamic Animation Multiplier
			if (uniqueFramesDrawn > 10)
			{
				fitness += (uniqueFramesDrawn * 100.0);
			}

			return (fitness, uniqueFramesDrawn > 0);
		}

		// =========================================================================
		// --- CRITERIA EVALUATION FUNCTIONS ---
		// =========================================================================

		/// <summary>
		/// Criterion A: Rewards the absolute breakthrough of discovering VRAM write commands.
		/// </summary>
		private double EvaluateVisualPresence(int activePixels)
		{
			return activePixels > 0 ? 1.0 : 0.0;
		}

		/// <summary>
		/// Criterion B: Limits visual bloat by rewarding shapes only under structural caps.
		/// </summary>
		private double EvaluateBoundedEnvelope(int activePixels)
		{
			if (activePixels >= 2 && activePixels <= 150) return 10.0;
			if (activePixels > 600) return -((activePixels - 600) * 5.0); // Severe over-saturation tax
			return 0.0;
		}

		struct ChainData
		{
			public int chainedPixels;
			public int minX;
			public int maxX;
			public int minY;
			public int maxY;
		}

		/// <summary>
		/// Fully optimized, zero-allocation variant of your shape chain explorer.
		/// It uses a flat array queue to prevent List-shifting bottlenecks.
		/// </summary>
		private void EvaluateShapeChainOptimized(int startPixel, bool[] visited, Habitat habitat, ref ChainData chainData)
		{
			// A small, high-speed stack allocation acting as our look-ahead queue window
			int[] queue = new int[256];
			int head = 0;
			int tail = 0;

			queue[tail++] = startPixel;
			visited[startPixel] = true;

			while (head < tail && tail < 256)
			{
				int currentPixel = queue[head++];

				int y = currentPixel / 64;
				int x = currentPixel % 64;

				chainData.chainedPixels++;
				if (x < chainData.minX) chainData.minX = x;
				if (x > chainData.maxX) chainData.maxX = x;
				if (y < chainData.minY) chainData.minY = y;
				if (y > chainData.maxY) chainData.maxY = y;

				// Scan 4-cardinal neighbors exactly like your original routing rules
				if (y > 0) TryEnqueueNeighbor(currentPixel - 64, queue, visited, habitat, ref tail);
				if (x < 63) TryEnqueueNeighbor(currentPixel + 1, queue, visited, habitat, ref tail);
				if (y < 63) TryEnqueueNeighbor(currentPixel + 64, queue, visited, habitat, ref tail);
				if (x > 0) TryEnqueueNeighbor(currentPixel - 1, queue, visited, habitat, ref tail);
			}
		}

		private void TryEnqueueNeighbor(int neighborPixel, int[] queue, bool[] visited, Habitat habitat, ref int tail)
		{
			if (!visited[neighborPixel] && habitat.ReadMemory(Habitat.VramOffset + neighborPixel) != 0)
			{
				visited[neighborPixel] = true;
				if (tail < 256)
				{
					queue[tail++] = neighborPixel;
				}
			}
		}

		public double EvaluateShapes(Habitat habitat)
		{
			double totalScore = 0.0;
			int globalNoiseDebris = 0;

			// FIX: Explicitly track visited pixels GLOBALLY across the frame 
			// so a conjoined chain is only evaluated exactly once.
			bool[] visited = new bool[Habitat.VramSize];

			for (int y = 0; y < 64; y++)
			{
				for (int x = 0; x < 64; x++)
				{
					int pixel = (y * 64) + x;

					// Skip if empty or already logged in a previous chain discovery pass
					if (habitat.ReadMemory(Habitat.VramOffset + pixel) == 0 || visited[pixel])
						continue;

					ChainData chainData = new ChainData
					{
						chainedPixels = 0,
						minX = x,
						maxX = x,
						minY = y,
						maxY = y
					};

					EvaluateShapeChainOptimized(pixel, visited, habitat, ref chainData);

					// --- THE SCORING RULES ENGINE ---

					// Calculate the dimensional scale boundaries of the shape
					int width = (chainData.maxX - chainData.minX) + 1;
					int height = (chainData.maxY - chainData.minY) + 1;
					int area = width * height;

					// Calculate the fill density ratio (how solid is this bounding box?)
					double fillDensity = (double)chainData.chainedPixels / area;

					// Constraint A: Keep it compact (fits in a maximum 20-pixel vertical/horizontal radius)
					// Constraint B: Ensure it has minimum structural substance (at least 4 conjoined pixels)
					if (width <= 20 && height <= 20 && chainData.chainedPixels >= 4)
					{
						// Constraint C: Take into account negative space!
						// A solid 4x4 block has a density of 1.0. A hollow glyph, character, 
						// or outline sits naturally between 20% and 65% density.
						if (fillDensity >= 0.20 && fillDensity <= 0.65)
						{
							// Highly reward complex conjoined structures with internal negative space
							totalScore += (chainData.chainedPixels * 75.0);

							// Extra credit: reward shapes displaying vertical height stacking complexity
							if (height >= 4)
							{
								totalScore += (height * 30.0);
							}
						}
						else
						{
							// If it's a solid, lazy block (density > 0.65), heavily penalize it
							globalNoiseDebris += chainData.chainedPixels;
						}
					}
					else
					{
						// Tracks loose scattered noise particles (<4px) or full screen flooding (>20px)
						globalNoiseDebris += chainData.chainedPixels;
					}
				}
			}

			// Apply a strict penalty for visual debris, solid blocks, or screen-wipes
			totalScore -= (globalNoiseDebris * 15.0);

			return Math.Max(0.0, totalScore);
		}


		/// <summary>
		/// Criterion C: Identifies compact, conjoined clusters.
		/// Rejects solid full screen fills or block flooding by checking internal negative space ratios.
		/// </summary>
		private double EvaluateCompactClustering(Habitat habitat)
		{
			double totalClusterScore = 0.0;
			int globalIsolatedNoise = 0;

			// Use a thread-safe local visited buffer array matching VRAM size
			bool[] visited = new bool[Habitat.VramSize];

			for (int y = 0; y < 64; y++)
			{
				for (int x = 0; x < 64; x++)
				{
					int currentIdx = (y * 64) + x;

					if (habitat.ReadMemory(Habitat.VramOffset + currentIdx) == 0 || visited[currentIdx])
						continue;

					// --- FOUND AN ANCHOR PIXEL: CALCULATE CONTOUR LIMITS ---
					int clusterPixelCount = 0;

					int minX = x, maxX = x;
					int minY = y, maxY = y;

					// Non-allocating local queue window using a small 256-cell allocation stack
					int[] checkQueue = new int[256];
					int head = 0, tail = 0;

					checkQueue[tail++] = currentIdx;
					visited[currentIdx] = true;

					while (head < tail && tail < 256)
					{
						int currIdx = checkQueue[head++];
						clusterPixelCount++;

						int cx = currIdx % 64;
						int cy = currIdx / 64;

						minX = Math.Min(minX, cx); maxX = Math.Max(maxX, cx);
						minY = Math.Min(minY, cy); maxY = Math.Max(maxY, cy);

						for (int dy = -1; dy <= 1; dy++)
						{
							for (int dx = -1; dx <= 1; dx++)
							{
								if (dx == 0 && dy == 0) continue;

								int nx = cx + dx;
								int ny = cy + dy;

								if (nx >= 0 && nx < 64 && ny >= 0 && ny < 64)
								{
									int neighborIdx = (ny * 64) + nx;

									if (habitat.ReadMemory(Habitat.VramOffset + neighborIdx) != 0 && !visited[neighborIdx])
									{
										visited[neighborIdx] = true;
										if (tail < 256) checkQueue[tail++] = neighborIdx;
									}
								}
							}
						}
					}

					// --- SPATIAL FILL RATIO EVALUATION (THE HOLLOW GATE) ---
					int shapeWidth = (maxX - minX) + 1;
					int shapeHeight = (maxY - minY) + 1;
					int boundingBoxArea = shapeWidth * shapeHeight;

					// Calculate what percentage of the bounding box is solid pixels
					double spatialDensityRatio = (double)clusterPixelCount / boundingBoxArea;

					// Strict Structural Gatekeeping Rules:
					// 1. Must be a conjoined shape (at least 4 pixels).
					// 2. Must fit inside your preferred maximum 20-pixel vertical/horizontal radius threshold.
					// 3. ANTI-FLOOD HOLLOW ENVELOPE: The shape density ratio must sit strictly between 20% and 65%.
					//    If it's over 65%, it's a solid, lazy block or a screen flood. Reject it completely!
					if (clusterPixelCount >= 4 && shapeWidth <= 20 && shapeHeight <= 20 &&
						spatialDensityRatio >= 0.20 && spatialDensityRatio <= 0.65)
					{
						// High fitness value for structurally complex, hollow/outlined shapes
						totalClusterScore += (clusterPixelCount * 60.0);

						// Bonus: reward structures that prioritize vertical complexity lines
						if (shapeHeight >= 4)
						{
							totalClusterScore += (shapeHeight * 30.0);
						}
					}
					else
					{
						// If it's loose noise dust, a solid sheet block, or an immense canvas wipe, count as trash noise debris
						globalIsolatedNoise += clusterPixelCount;
					}
				}
			}

			// Apply severe penalties for full screen flooding or dense pixel clumps
			totalClusterScore -= (globalIsolatedNoise * 15.0);

			return Math.Max(0.0, totalClusterScore);
		}



		/// <summary>
		/// Criterion D: Inspects pixel matrices abstractly to locate characters, loops, and junctions.
		/// </summary>
		private double EvaluateAlphanumericGlyphs(Habitat habitat)
		{
			int verticalStrokes = 0;
			int junctions = 0;
			int internalHoles = 0;

			for (int y = 1; y < 63; y++)
			{
				for (int x = 1; x < 63; x++)
				{
					int addr = Habitat.VramOffset + (y * 64) + x;
					if (habitat.ReadMemory(addr) != 0)
					{
						bool hasUp = habitat.ReadMemory(addr - 64) != 0;
						bool hasDown = habitat.ReadMemory(addr + 64) != 0;
						bool hasLeft = habitat.ReadMemory(addr - 1) != 0;
						bool hasRight = habitat.ReadMemory(addr + 1) != 0;

						if (hasUp && hasDown) verticalStrokes++;
						if ((hasUp || hasDown) && (hasLeft || hasRight)) junctions++;
					}
					else
					{
						// Detect trapped negative space (the hollow loops inside 0, O, 8, etc.)
						if (habitat.ReadMemory(addr - 64) != 0 && habitat.ReadMemory(addr + 64) != 0 &&
							habitat.ReadMemory(addr - 1) != 0 && habitat.ReadMemory(addr + 1) != 0)
						{
							internalHoles++;
						}
					}
				}
			}

			// Apply composite multiplier weights to structural features
			double glyphScore = 0.0;
			glyphScore += (verticalStrokes * 5.0);
			glyphScore += (junctions * 15.0);
			glyphScore += (internalHoles * 150.0);
			return glyphScore;
		}

		/// <summary>
		/// Criterion E: Measures if rendering clusters correlate movements to signed external signals.
		/// </summary>
		private (double score, int nextY) EvaluateInputIntegration(Habitat habitat, sbyte targetVelocity, int lastY, bool isLeftPlayer)
		{
			long sumY = 0;
			long pixelCount = 0;

			int startX = isLeftPlayer ? 0 : 57;
			int endX = isLeftPlayer ? 6 : 63;

			for (int y = 0; y < 64; y++)
			{
				for (int x = startX; x <= endX; x++)
				{
					if (habitat.ReadMemory(Habitat.VramOffset + (y * 64) + x) != 0)
					{
						sumY += y;
						pixelCount++;
					}
				}
			}

			if (pixelCount == 0) return (0.0, -1);

			int currentCenterY = (int)(sumY / pixelCount);
			double integrationBonus = 0.0;

			if (lastY != -1)
			{
				int actualDeltaY = currentCenterY - lastY;
				// If movement vector matching matches incoming velocity input vector signs, reward heavily
				if ((targetVelocity > 0 && actualDeltaY > 0) ||
					(targetVelocity < 0 && actualDeltaY < 0) ||
					(targetVelocity == 0 && actualDeltaY == 0))
				{
					integrationBonus += 150.0;
				}
			}

			return (integrationBonus, currentCenterY);
		}

		/// <summary>
		/// Criterion F: Rewards codebases that read or track internal calculations inside data RAM blocks.
		/// </summary>
		private double EvaluateMemoryDispersion(Habitat habitat)
		{
			int utilizedCells = 0;
			for (int i = 0; i < Habitat.RamSize; i++)
			{
				if (habitat.ReadMemory(Habitat.RamOffset + i) != 0) utilizedCells++;
			}
			return utilizedCells * 5.0;
		}

		/// <summary>
		/// Criterion G: Rewards longevity and execution stamina across the timeline.
		/// </summary>
		private double EvaluateExecutionVitality(long totalInstructions)
		{
			return totalInstructions * 0.1;
		}

		/// <summary>
		/// Criterion H: Apples strict modifiers depending on processor health exit states.
		/// </summary>
		private double ApplyStabilityModifiers(double currentFitness, CPU cpu)
		{
			if (!cpu.IsRunning() && !cpu.IsHalted)
			{
				// Soft crash penalty: cut total earned value down to 25% to allow 
				// functional micro-sequences to pass down their traits while weeding out volatile code.
				return currentFitness * 0.25;
			}

			// Bonus points for surviving completely unscathed or stepping RIP forwards gracefully
			return currentFitness + (cpu.RIP * 0.1);
		}
	}
}
