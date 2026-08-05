using System;
using System.Diagnostics;

namespace GeneticPong
{
	internal class FitnessEvaluator
	{
		// Structure to snapshot a shape's physical properties for frame-to-frame movement tracking
		private struct TrackedShape
		{
			public int PixelCount;
			public int Width;
			public int Height;
			public int BoundsX;
			public int BoundsY;
			public int[] PixelIndices;
		}

		public struct FitnessScore
		{
			public bool canRender = false;
			public double fitness = 0.0;
			public double visualPresence = 0.0;
			public double boundedEnvelope = 0.0;
			public double activeErasure = 0.0;
			public double shapeMovement = 0.0;
			public double shapes = 0.0;
			public double compactClustering = 0.0;
			public double alphaNumeric = 0.0;
			public double memoryDispersion = 0.0;
			public double executionVitality = 0.0;
			public double ramAsciiScore = 0.0;
			public double ramNeatness = 0.0;

			public FitnessScore()
			{
			}

			public void Finalize(bool _canRender)
			{
				canRender = _canRender;
				fitness = visualPresence + boundedEnvelope + compactClustering + alphaNumeric + shapes + activeErasure + shapeMovement + memoryDispersion + executionVitality + ramAsciiScore + ramNeatness;
			}

			public void DebugPrint(string title)
			{
				//Debug.WriteLine($"visualPresence: {visualPresence:F0} boundedEnvelope: {boundedEnvelope:F0} compactClustering: {compactClustering:F0} alphaNumeric: {alphaNumeric:F0} shapes: {shapes:F0} activeErasure: {activeErasure:F0} shapeMovement: {shapeMovement:F0} memoryDispersion: {memoryDispersion:F0} executionVitality: {executionVitality:F1} ramAsciiScore: {ramAsciiScore:F0}");
				System.Diagnostics.Debug.WriteLine($"\n==================================================================");
				System.Diagnostics.Debug.WriteLine($"   CRITERIA DETAILED ANALYSIS PROFILE DUMP: {title}   ");
				System.Diagnostics.Debug.WriteLine($"==================================================================");
				System.Diagnostics.Debug.WriteLine($" -> Total Fitness:        {fitness:F4}");
				System.Diagnostics.Debug.WriteLine($" -> Can Render Gate:      {canRender}");
				System.Diagnostics.Debug.WriteLine($" ----------------------------------------------------------------");
				System.Diagnostics.Debug.WriteLine($" -> Visual Presence:      {visualPresence:F0}");
				System.Diagnostics.Debug.WriteLine($" -> Bounded Envelope:     {boundedEnvelope:F0}");
				System.Diagnostics.Debug.WriteLine($" -> Active Erasure:       {activeErasure:F0}");
				System.Diagnostics.Debug.WriteLine($" -> Shape Movement:       {shapeMovement:F0}");
				System.Diagnostics.Debug.WriteLine($" -> Shapes (Depth Ratio): {shapes:F4}");
				System.Diagnostics.Debug.WriteLine($" -> Compact Clustering:   {compactClustering:F0}");
				System.Diagnostics.Debug.WriteLine($" -> Alphanumeric Glyphs:  {alphaNumeric:F0}");
				System.Diagnostics.Debug.WriteLine($" -> Memory Dispersion:    {memoryDispersion:F0}");
				System.Diagnostics.Debug.WriteLine($" -> Execution Vitality:   {executionVitality:F4}");
				System.Diagnostics.Debug.WriteLine($" -> RAM ASCII Words:      {ramAsciiScore:F0}");
				System.Diagnostics.Debug.WriteLine($" -> RAM Neatness:         {ramNeatness:F0}");
				System.Diagnostics.Debug.WriteLine($"==================================================================\n");
			}
		}

		public FitnessScore Evaluate(byte[] genome, Habitat habitat, CPU cpu)
		{
			habitat.LoadProgram(genome);
			habitat.ClearEnvironmentState();
			cpu.Reset();

			FitnessScore score = new FitnessScore();
			int totalFrames = 100;
			long totalInstructionsExecuted = 0;

			bool hasBreachedCoverageLimit = false;

			byte[] lastFrameBuffer = new byte[Habitat.VramSize];
			int uniqueFramesDrawn = 0;

			List<TrackedShape> currentFrameShapes = new List<TrackedShape>();
			List<TrackedShape> previousFrameShapes = new List<TrackedShape>();

			// --- ADDED: THE HISTORICAL SHAPE ARCHIVE TRACKER ---
			// Accumulates every validated structure found across all 100 frames
			List<TrackedShape> runHistoryShapesArchive = new List<TrackedShape>();

			for (int f = 0; f < totalFrames; f++)
			{
				if (!cpu.IsRunning()) break;

				sbyte p1InputVelocity = (sbyte)(f % 20 < 10 ? 2 : -2);
				sbyte p2InputVelocity = (sbyte)(f % 30 < 15 ? -2 : 2);
				habitat.WriteMemory(Habitat.InputOffset + 1, (byte)p1InputVelocity);
				habitat.WriteMemory(Habitat.InputOffset + 2, (byte)p2InputVelocity);

				int remainingCycles = Habitat.CyclesPerFrame;
				while (remainingCycles > 0 && cpu.IsRunning())
				{
					int cycleCost = cpu.ExecuteOneInstruction(habitat);
					remainingCycles -= cycleCost;
					if (cycleCost > 0) totalInstructionsExecuted++;
				}

				int currentActivePixels = 0;
				int frameDifferences = 0;

				for (int i = 0; i < Habitat.VramSize; i++)
				{
					byte currentPixel = habitat.ReadMemory(Habitat.VramOffset + i);
					if (currentPixel != 0) currentActivePixels++;
					if (currentPixel != lastFrameBuffer[i]) frameDifferences++;
					lastFrameBuffer[i] = currentPixel;
				}

				if (IsScreenCoverageViolated(currentActivePixels))
				{
					hasBreachedCoverageLimit = true;
				}

				currentFrameShapes.Clear();
				ExtractTrackedShapes(habitat, currentFrameShapes);

				// Record the current frame's discovered objects straight into our historical archive
				runHistoryShapesArchive.AddRange(currentFrameShapes);

				// High-frequency per-frame timeline streams
				score.visualPresence += EvaluateVisualPresence(currentActivePixels);
				score.boundedEnvelope += EvaluateBoundedEnvelope(currentActivePixels);
				score.shapeMovement += EvaluateShapeMovement(currentFrameShapes, previousFrameShapes);
				score.activeErasure += EvaluateActiveErasure(habitat);

				previousFrameShapes.Clear();
				previousFrameShapes.AddRange(currentFrameShapes);

				habitat.TriggerNativeVsync(ref cpu);

				if (frameDifferences > 0 && frameDifferences < 250)
				{
					uniqueFramesDrawn++;
				}
			}

			// --- REFACTORED: POST-RUN EVALUATION CRITERIA ---
			// Pass our full historical archive list directly into your updated shape validator!
			score.shapes = EvaluateShapesFromHistory(runHistoryShapesArchive);

			score.compactClustering = EvaluateCompactClustering(habitat);
			score.alphaNumeric = EvaluateAlphanumericGlyphs(habitat);
			score.memoryDispersion = EvaluateMemoryDispersion(habitat);

			// Ensure your execution vitality gate receives the updated score target
			score.executionVitality = EvaluateExecutionVitality(totalInstructionsExecuted, score.shapes, score.alphaNumeric, score.compactClustering);
			score.ramAsciiScore = EvaluateRamAsciiText(habitat);
			score.ramNeatness = EvaluateMemoryDefragmentation(habitat);


			if (score.shapeMovement > 0)
			{
				score.shapeMovement += 20000;
			}

			score.Finalize(uniqueFramesDrawn > 0 && !hasBreachedCoverageLimit);

			if (hasBreachedCoverageLimit)
			{
				score.fitness = score.memoryDispersion + (score.executionVitality * 0.01);
			}

			score.fitness = ApplyStabilityModifiers(score.fitness, cpu);

			if (uniqueFramesDrawn > 10 && !hasBreachedCoverageLimit)
			{
				score.fitness += (uniqueFramesDrawn * 100.0);
			}

			return score;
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

		/// <summary>
		/// Core structural scanner shared between evaluation and extraction tracks.
		/// Computes strict pixel extents and density signatures natively on a pre-allocated queue.
		/// </summary>
		private bool AnalyzeShapeStructure(
	int startPixel,
	bool[] visited,
	int[] queue,
	Habitat habitat,
	out int chainedPixels,
	out int strictWidth,
	out int strictHeight,
	out double fillDensity,
	out int minX,
	out int minY)
		{
			int head = 0;
			int tail = 0;
			chainedPixels = 0;

			minX = startPixel % 64;
			minY = startPixel / 64;

			int tempMinX = minX, tempMaxX = minX;
			int tempMinY = minY, tempMaxY = minY;

			queue[tail++] = startPixel;
			visited[startPixel] = true;

			while (head < tail && tail < 1024)
			{
				int currentPixel = queue[head++];
				int cy = currentPixel / 64;
				int cx = currentPixel % 64;

				chainedPixels++;

				if (cx < tempMinX) tempMinX = cx;
				if (cx > tempMaxX) tempMaxX = cx;
				if (cy < tempMinY) tempMinY = cy;
				if (cy > tempMaxY) tempMaxY = cy;

				if (cy > 0) TryEnqueueNeighbor(currentPixel - 64, queue, visited, habitat, ref tail);
				if (cx < 63) TryEnqueueNeighbor(currentPixel + 1, queue, visited, habitat, ref tail);
				if (cy < 63) TryEnqueueNeighbor(currentPixel + 64, queue, visited, habitat, ref tail);
				if (cx > 0) TryEnqueueNeighbor(currentPixel - 1, queue, visited, habitat, ref tail);
			}

			minX = tempMinX;
			minY = tempMinY;

			// Compute physical layout borders based on true maximum pixel distances
			strictWidth = 0;
			strictHeight = 0;

			for (int i = 0; i < head; i++)
			{
				for (int j = i; j < head; j++)
				{
					int x1 = queue[i] % 64; int y1 = queue[i] / 64;
					int x2 = queue[j] % 64; int y2 = queue[j] / 64;

					int dx = Math.Abs(x1 - x2) + 1;
					int dy = Math.Abs(y1 - y2) + 1;

					if (dx > strictWidth) strictWidth = dx;
					if (dy > strictHeight) strictHeight = dy;
				}
			}

			int strictChainedArea = strictWidth * strictHeight;
			fillDensity = (double)chainedPixels / strictChainedArea;

			return strictWidth <= 30 && strictHeight <= 30 && chainedPixels >= 20;
		}

		private double EvaluateShapesFromHistory(List<TrackedShape> shapesHistory)
		{
			double totalScore = 0.0;
			int globalNoiseDebris = 0;
			int totalUniqueDiscoveredCount = 0;

			// Registration database to record unique shape layouts discovered by this candidate
			HashSet<string> uniqueShapeSignaturesRegistry = new HashSet<string>();

			foreach (var shape in shapesHistory)
			{
				// --- COMPUTE ENVELOPE FOOTPRINT SIGNATURE ---
				// We format a compressed relative offset text layout token representing 
				// the shape's exact coordinate blueprint structure.
				System.Text.StringBuilder signatureBuilder = new System.Text.StringBuilder();
				signatureBuilder.Append($"{shape.PixelCount}_{shape.Width}_{shape.Height}_");

				for (int i = 0; i < shape.PixelCount; i++)
				{
					// Normalize coordinates relative to top-left bounds to make the signature position-independent!
					int relativeIndex = shape.PixelIndices[i] - (shape.BoundsY * 64 + shape.BoundsX);
					signatureBuilder.Append($"{relativeIndex},");
				}

				string shapeFingerprint = signatureBuilder.ToString();

				// --- ANTI-DUPLICATE GATEWAY FILTER ---
				// If this exact structural fingerprint signature was already found and scored 
				// on a previous frame loop tick, bypass it completely! No free points for idling.
				if (uniqueShapeSignaturesRegistry.Contains(shapeFingerprint))
				{
					continue;
				}

				// Commit the newly discovered layout profile signature to the registry database
				uniqueShapeSignaturesRegistry.Add(shapeFingerprint);
				totalUniqueDiscoveredCount++;

				// --- CORES COMPLEXITY EVALUATION GATES ---
				// We re-verify your strict chained density calculations inside our unique lookup tracks
				int area = shape.Width * shape.Height;
				double fillDensity = (double)shape.PixelCount / area;

				if (shape.Width <= 30 && shape.Height <= 30 && shape.PixelCount >= 20)
				{
					if (fillDensity >= 0.20 && fillDensity <= 0.50)
					{
						// Limit structural rewards to the top 5 most complex unique variations discovered
						if (totalUniqueDiscoveredCount <= 5)
						{
							double verticalThicknessRatio = (double)shape.PixelCount / shape.Width;

							if (shape.Height > 16 || verticalThicknessRatio < 1.5)
							{
								totalScore += 0.0;
							}
							else
							{
								// Reward calculation cleanly scales by vertical density footprint complexity
								double heightMultiplier = shape.Height * shape.Height;
								totalScore += (shape.PixelCount * 0.1) * heightMultiplier * verticalThicknessRatio;

								if (shape.Height >= 4 && shape.Height <= 12)
								{
									totalScore += (shape.Height * 5.0);
								}
							}
						}
						else
						{
							globalNoiseDebris += shape.PixelCount;
						}
					}
					else
					{
						globalNoiseDebris += shape.PixelCount;
					}
				}
				else
				{
					globalNoiseDebris += shape.PixelCount;
				}
			}

			// Apply soft penalty dampening for cluttering memory with un-used rejected geometries
			totalScore -= (globalNoiseDebris * 0.01);
			return Math.Max(0.0, totalScore);
		}

		/// <summary>
		/// Compares the unique silhouette mask profile across frames.
		/// If the structural pattern matches exactly but its coordinate bounds changed, reward movement.
		/// </summary>
		private double EvaluateShapeMovement(List<TrackedShape> current, List<TrackedShape> previous)
		{
			double frameMovementTally = 0.0;

			foreach (var curShape in current)
			{
				foreach (var prevShape in previous)
				{
					if (curShape.PixelCount == prevShape.PixelCount &&
						curShape.Width == prevShape.Width &&
						curShape.Height == prevShape.Height)
					{
						bool isIdenticalStructure = true;

						for (int i = 0; i < curShape.PixelCount; i++)
						{
							int curRelIdx = curShape.PixelIndices[i] - (curShape.BoundsY * 64 + curShape.BoundsX);
							int prevRelIdx = prevShape.PixelIndices[i] - (prevShape.BoundsY * 64 + prevShape.BoundsX);

							if (curRelIdx != prevRelIdx)
							{
								isIdenticalStructure = false;
								break;
							}
						}

						if (isIdenticalStructure)
						{
							int dx = curShape.BoundsX - prevShape.BoundsX;
							int dy = curShape.BoundsY - prevShape.BoundsY;

							// Verify authentic continuous spatial velocity steps frame-to-frame
							if ((dx != 0 || dy != 0) && Math.Abs(dx) <= 4 && Math.Abs(dy) <= 4)
							{
								// Scale the frame-level tracking value conservatively.
								// We multiply the pixel mass by the velocity speed steps taken.
								double speedStepFactor = Math.Max(Math.Abs(dx), Math.Abs(dy));
								frameMovementTally += curShape.PixelCount * (speedStepFactor * 0.1);
							}
						}
					}
				}
			}
			return frameMovementTally;
		}

		/// <summary>
		/// Extracts independent conjoined shapes and captures their exact 
		/// bounding dimensions along with the surrounding background pixels.
		/// </summary>
		private void ExtractTrackedShapes(Habitat habitat, List<TrackedShape> shapesList)
		{
			bool[] visited = new bool[Habitat.VramSize];
			int[] queue = new int[1024];

			for (int y = 0; y < 64; y++)
			{
				for (int x = 0; x < 64; x++)
				{
					int pixel = (y * 64) + x;

					// FIX: Match the identical absolute VRAM memory pointer mappings
					if (habitat.ReadMemory(Habitat.VramOffset + pixel) == 0 || visited[pixel])
						continue;

					if (AnalyzeShapeStructure(pixel, visited, queue, habitat,
						out int chainedPixels, out int width, out int height, out double fillDensity,
						out int minX, out int minY))
					{
						if (fillDensity >= 0.20 && fillDensity <= 0.50)
						{
							int[] completeIndices = new int[chainedPixels];
							Array.Copy(queue, 0, completeIndices, 0, chainedPixels);

							TrackedShape shape = (new TrackedShape
							{
								PixelCount = chainedPixels,
								Width = width,
								Height = height,
								BoundsX = minX,
								BoundsY = minY,
								PixelIndices = completeIndices
							});
							shapesList.Add(shape);
							//DebugDrawTrackedShape(shape);
						}
					}
				}
			}
		}

		private void DebugDrawTrackedShape(TrackedShape shape)
		{
			System.Diagnostics.Debug.WriteLine($"--- DEBUG DRAW SHAPE (Size: {shape.PixelCount}px, Dim: {shape.Width}x{shape.Height}, Pos: {shape.BoundsX},{shape.BoundsY}) ---");

			// Initialize the grid to match the shape's exact strict dimensions
			bool[,] shapeGrid = new bool[shape.Height, shape.Width];

			for (int i = 0; i < shape.PixelCount; i++)
			{
				int globalVramPixelIndex = shape.PixelIndices[i];

				// Unpack the absolute 2D screen coordinate values from the VRAM index offset
				int globalY = globalVramPixelIndex / 64;
				int globalX = globalVramPixelIndex % 64;

				// Normalize the coordinates relative to the shape's true top-left boundary block 
				// (BoundsX, BoundsY) to map them perfectly onto our localized text grid canvas layout
				int localizedX = globalX - shape.BoundsX;
				int localizedY = globalY - shape.BoundsY;

				if (localizedX >= 0 && localizedX < shape.Width && localizedY >= 0 && localizedY < shape.Height)
				{
					shapeGrid[localizedY, localizedX] = true;
				}
			}

			// Print the rows to fit the shape's exact strict bounding height footprint
			for (int r = 0; r < shape.Height; r++)
			{
				System.Text.StringBuilder lineBuilder = new System.Text.StringBuilder();

				for (int c = 0; c < shape.Width; c++)
				{
					if (shapeGrid[r, c])
					{
						lineBuilder.Append("■ ");
					}
					else
					{
						lineBuilder.Append(". "); // Authentically verified interior negative empty cells
					}
				}

				System.Diagnostics.Debug.WriteLine(lineBuilder.ToString());
			}
			System.Diagnostics.Debug.WriteLine("------------------------------------------------------------------");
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
		private double EvaluateExecutionVitality(long totalInstructions, double shapesScore, double alphaNumericScore, double clusterScore)
		{
			// Calculate the raw native instruction tally (Original baseline: 0.1 points per execution)
			double rawVitalityScore = totalInstructions * 0.1;

			// Calculate if this candidate successfully achieved ANY complex visual metrics milestones
			double totalVisualComplexityScore = shapesScore + alphaNumericScore + clusterScore;

			if (totalVisualComplexityScore <= 0.0)
			{
				// --- THE LAZY LOOP CRUSHER ---
				// If the program ran thousands of instructions but drew absolutely nothing of value,
				// we aggressively slash its vitality score down to a tiny fraction.
				// A 43,000 point loop instantly shrivels to 43 points!
				return rawVitalityScore * 0.001;
			}

			// If it actually drew valid geometry or text elements, unlock the full reward!
			return rawVitalityScore;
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

		/// <summary>
		/// Criterion J: Checks absolute screen coverage density boundaries.
		/// Hard-gates the candidate: returns true if the program violates the 25% maximum 
		/// screen area coverage cap, immediately invalidating any drawing rewards.
		/// </summary>
		private bool IsScreenCoverageViolated(int activePixels)
		{
			// 4096 total canvas pixels * 0.25 max cap = 1,024 pixels hard limit
			const int maxAllowablePixels = 1024;

			// If it breaches the 25% boundary envelope, flag it as a violation!
			return activePixels > maxAllowablePixels;
		}

		/// <summary>
		/// Criterion K: Evaluates active screen erasure.
		/// Rewards cleaning trailing pixels, but aggressively zeros out points if it detects
		/// full-screen high-frequency strobe/flicker patterns.
		/// </summary>
		private double EvaluateActiveErasure(Habitat habitat)
		{
			int successfullyErasedPixels = 0;
			int redrawnPixels = 0;

			// Track the absolute count of coordinates hitting true color-spam violations
			int trueOverdrawnPixelsCount = 0;
			long totalExcessColorSpamWrites = 0;

			int vramEndAddress = Habitat.VramOffset + Habitat.VramSize;

			for (int i = Habitat.VramOffset; i < vramEndAddress; i++)
			{
				List<byte> history = habitat._hardwareMemory[i];
				int totalWriteCount = history.Count;

				if (totalWriteCount > 0)
				{
					bool startedAtZero = history[0] == 0;
					bool gotSetToZero = false;
					bool gotSetToNonZero = false;

					// --- LIVE TIMELINE SEQUENCE STATE ENGINE ---
					bool insideDrawingPhaseAfterClear = false;
					int colorWritesAfterClearCount = 0;

					foreach (byte historyByte in history)
					{
						if (historyByte == 0)
						{
							gotSetToZero = true;
							// Any subsequent non-zero writes from this point forward enter the drawing phase
							insideDrawingPhaseAfterClear = true;
						}
						else
						{
							gotSetToNonZero = true;

							if (insideDrawingPhaseAfterClear)
							{
								colorWritesAfterClearCount++;
							}
						}
					}

					// 1. Evaluate clean procedural cleanup tracks
					if (!startedAtZero && gotSetToZero)
					{
						successfullyErasedPixels++;
						if (gotSetToNonZero)
						{
							redrawnPixels++;
						}
					}

					// --- THE TRUE OVERDRAW PENALTY PASS ---
					// A perfect clear-then-draw engine only needs EXACTLY ONE color write 
					// to a coordinate after zeroing it out. If it writes 2 or more times,
					// it is spamming multiple colors into the same pixel before VSYNC!
					if (colorWritesAfterClearCount > 1)
					{
						trueOverdrawnPixelsCount++;
						totalExcessColorSpamWrites += (colorWritesAfterClearCount - 1);
					}
				}
			}

			// Calculate a balanced baseline reward for clean rendering mechanics
			double score = (successfullyErasedPixels * 3.0) + (redrawnPixels * 4.0);

			// Apply a direct, scaled penalty ONLY if true color-spam overdrawing is verified.
			// This leaves legitimate zero-clearing loops completely unpenalized!
			if (trueOverdrawnPixelsCount > 0)
			{
				// Scaled to match your 75,000+ points shape milestones perfectly
				double spamPenaltyMultiplier = 25.0;
				score -= (trueOverdrawnPixelsCount * totalExcessColorSpamWrites * spamPenaltyMultiplier);
			}

			return score;
		}

		/// <summary>
		/// Criterion L: Scans scratchpad RAM for human-readable English strings.
		/// Validates string chunks against an allowlisted word dictionary to eliminate noise rewards.
		/// </summary>
		private double EvaluateRamAsciiText(Habitat habitat)
		{
			double totalAsciiScore = 0.0;
			int currentStringRunLength = 0;

			// Reusable byte array buffer to collect the raw characters of a text run
			List<byte> currentStringBytes = new List<byte>();
			List<string> discoveredValidWords = new List<string>();

			for (int i = 0; i < Habitat.RamSize; i++)
			{
				byte currentByte = habitat.ReadMemory(Habitat.RamOffset + i);

				// Scan standard alphanumeric characters (A-Z, a-z, 0-9)
				if ((currentByte >= 0x41 && currentByte <= 0x5A) || // Uppercase
					(currentByte >= 0x61 && currentByte <= 0x7A) || // Lowercase
					(currentByte >= 0x30 && currentByte <= 0x39))   // Numbers
				{
					currentStringRunLength++;
					currentStringBytes.Add(currentByte);
				}
				else
				{
					// --- END OF STRING TRACK BOUNDARY ---
					if (currentStringRunLength >= 2) // Check words that are at least 2 characters long (like 'HI')
					{
						// Convert the raw memory bytes to a clean string
						char[] chars = new char[currentStringBytes.Count];
						for (int c = 0; c < currentStringBytes.Count; c++)
						{
							chars[c] = (char)currentStringBytes[c];
						}
						string parsedWord = new string(chars);

						// --- THE DICTIONARY GATE ---
						// We ONLY reward the genome if the string matches an actual English word!
						if (WordRegistry.EnglishWords.Contains(parsedWord.ToUpper()))
						{
							// Scale reward exponentially by word length to highly value complete words
							totalAsciiScore += (parsedWord.Length * 1000.0);
							discoveredValidWords.Add(parsedWord);
						}
					}

					// Clear current tracking blocks for the next memory scan pass
					currentStringRunLength = 0;
					currentStringBytes.Clear();
				}
			}

			// Final verification pass in case a word was trailing right up to the final edge of RAM
			if (currentStringRunLength >= 2)
			{
				char[] chars = new char[currentStringBytes.Count];
				for (int c = 0; c < currentStringBytes.Count; c++) chars[c] = (char)currentStringBytes[c];
				string parsedWord = new string(chars);

				if (WordRegistry.EnglishWords.Contains(parsedWord.ToUpper()))
				{
					totalAsciiScore += (parsedWord.Length * 1000.0);
					discoveredValidWords.Add(parsedWord);
				}
			}

			// --- CONSOLE TELEMETRY ATTACHMENT ---
			if (totalAsciiScore > 0)
			{
				string combinedTextOutput = string.Join(" | ", discoveredValidWords);
				Debug.WriteLine($"[WORD DISCOVERY] Score: {totalAsciiScore:F0} -> Matches: \"{combinedTextOutput}\"");
			}

			return totalAsciiScore;
		}

		/// <summary>
		/// Criterion M: Evaluates scratchpad RAM layout discipline.
		/// Applies a continuous address gravity pull toward the bottom and rewards 
		/// unfragmented, packed data blocks without setting a hardcoded containment boundary [Query-relevant Context].
		/// </summary>
		private double EvaluateMemoryDefragmentation(Habitat habitat)
		{
			double structuralScore = 0.0;

			// Keep track of memory properties across our scan
			int totalActiveBytesCount = 0;
			int continuousSegmentLinks = 0;
			bool wasPreviousByteActive = false;

			for (int i = 0; i < Habitat.RamSize; i++)
			{
				byte currentByte = habitat.ReadMemory(Habitat.RamOffset + i);

				if (currentByte != 0)
				{
					totalActiveBytesCount++;

					// --- 1. CONTINUOUS MEMORY GRAVITY TAX ---
					// We calculate where this byte lives relative to the total RAM capacity (0.0 to 1.0).
					// Low addresses take practically zero penalty. High addresses take an exponentially heavier fee.
					// This creates a smooth gradient pushing data toward the bottom without a fixed "pen" wall [Query-relevant Context].
					double addressHeightRatio = (double)i / Habitat.RamSize;
					double gravityTax = 250.0 * (addressHeightRatio * addressHeightRatio);
					structuralScore -= gravityTax;

					// --- 2. CONTIGUITY TRACKING ---
					// If this byte sits right next to another active data byte, reward the unfragmented packing
					if (wasPreviousByteActive)
					{
						continuousSegmentLinks++;
					}

					wasPreviousByteActive = true;
				}
				else
				{
					wasPreviousByteActive = false;
				}
			}

			// If the program uses RAM cleanly, reward it proportionally for packed contiguity segments
			if (totalActiveBytesCount > 0)
			{
				// High bonus for long, unbroken data blocks
				structuralScore += (continuousSegmentLinks * 50.0);

				// Calculate fragmentation ratio: packed links relative to total active bytes.
				// A perfectly defragmented single block yields a thickness factor close to 1.0.
				double defragThicknessFactor = (double)continuousSegmentLinks / totalActiveBytesCount;
				structuralScore += (defragThicknessFactor * 1000.0);
			}
			else
			{
				// If they use absolutely zero RAM, grant zero rewards or penalties
				return 0.0;
			}

			return structuralScore;
		}
	}
}
