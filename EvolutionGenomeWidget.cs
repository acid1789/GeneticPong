using System;
using System.Drawing;
using System.Windows.Forms;
using static GeneticPong.FitnessEvaluator;

namespace GeneticPong
{
	internal class EvolutionGenomeWidget : UserControl
	{
		// Visual component references
		private readonly GroupBox _outerGroupBox;
		private readonly EvolutionDisplayCanvas _displayCanvas;
		private readonly Label _lblGenomeSize;

		// --- ADDED: EXPLICIT TELEMETRY LABEL COMPONENT MATRIX ---
		private readonly Label _lblFitness;
		private readonly Label _lblVisualPresence;
		private readonly Label _lblBoundedEnvelope;
		private readonly Label _lblActiveErasure;
		private readonly Label _lblShapeMovement;
		private readonly Label _lblShapes;
		private readonly Label _lblCompactClustering;
		private readonly Label _lblAlphaNumeric;
		private readonly Label _lblMemoryDispersion;
		private readonly Label _lblExecutionVitality;
		private readonly Label _lblRamAsciiScore;
		private readonly Label _lblRamNeatness;

		private FitnessScore _currentCachedScore;

		public EvolutionGenomeWidget()
		{
			// --- CRITICAL BOUNDARY LOCKS ---
			// FIXED: Expanded design layout height vertically from 320 to 540 pixels 
			// to securely encapsulate the entire 11-row telemetry score panel grid.
			Size designSize = new Size(268, 622);
			this.Size = designSize;
			this.MinimumSize = designSize;
			this.MaximumSize = designSize;

			this.AutoSize = false;
			this.Padding = new Padding(0);
			this.Margin = new Padding(0);
			this.BackColor = Color.Transparent;

			// 1. Initialize the Structural Outer GroupBox
			_outerGroupBox = new GroupBox
			{
				Text = "Generation: Initializing...",
				Location = new Point(0, 0),
				Size = designSize,
				Margin = new Padding(0),
				Padding = new Padding(0),
				Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
			};

			// 2. Initialize the Nested Specialty Evolution Canvas Control
			_displayCanvas = new EvolutionDisplayCanvas
			{
				Location = new Point(6, 30),
				Margin = new Padding(0),
				Padding = new Padding(0),
				Size = new Size(256, 256)
			};

			// 3. Initialize the Structural Byte Size Label String
			_lblGenomeSize = new Label
			{
				Text = "Size Bytes: -",
				Location = new Point(6, 286),
				Size = new Size(256, 26),
				Font = new Font("Segoe UI", 9F, FontStyle.Bold), // Emphasized layout head
				Margin = new Padding(0),
				Padding = new Padding(0),
				TextAlign = ContentAlignment.MiddleLeft
			};

			// --- 4. INITIALIZE DETAILED TELEMETRY PROFILE ROWS ---
			// We cleanly sequence distinct 18-pixel high row panels downward
			Font subFont = new Font("Segoe UI", 8.5F, FontStyle.Regular);
			int rowHeight = 26;
			int startY = 310;

			_lblFitness = CreateScoreLabel("Total Fitness: -", startY + (rowHeight * 0), subFont, true);
			_lblVisualPresence = CreateScoreLabel("Visual Presence: -", startY + (rowHeight * 1), subFont, false);
			_lblBoundedEnvelope = CreateScoreLabel("Bounded Envelope: -", startY + (rowHeight * 2), subFont, false);
			_lblActiveErasure = CreateScoreLabel("Active Erasure: -", startY + (rowHeight * 3), subFont, false);
			_lblShapeMovement = CreateScoreLabel("Shape Movement: -", startY + (rowHeight * 4), subFont, false);
			_lblShapes = CreateScoreLabel("Shapes (Depth): -", startY + (rowHeight * 5), subFont, false);
			_lblCompactClustering = CreateScoreLabel("Compact Clustering: -", startY + (rowHeight * 6), subFont, false);
			_lblAlphaNumeric = CreateScoreLabel("Alphanumeric Glyphs: -", startY + (rowHeight * 7), subFont, false);
			_lblMemoryDispersion = CreateScoreLabel("Memory Dispersion: -", startY + (rowHeight * 8), subFont, false);
			_lblExecutionVitality = CreateScoreLabel("Execution Vitality: -", startY + (rowHeight * 9), subFont, false);
			_lblRamAsciiScore = CreateScoreLabel("RAM ASCII Words: -", startY + (rowHeight * 10), subFont, false);
			_lblRamNeatness = CreateScoreLabel("RAM Neatness: -", startY + (rowHeight * 11), subFont, false);

			// Nest all architectural components into the master UI container
			_outerGroupBox.Controls.Add(_displayCanvas);
			_outerGroupBox.Controls.Add(_lblGenomeSize);
			_outerGroupBox.Controls.Add(_lblFitness);
			_outerGroupBox.Controls.Add(_lblVisualPresence);
			_outerGroupBox.Controls.Add(_lblBoundedEnvelope);
			_outerGroupBox.Controls.Add(_lblActiveErasure);
			_outerGroupBox.Controls.Add(_lblShapeMovement);
			_outerGroupBox.Controls.Add(_lblShapes);
			_outerGroupBox.Controls.Add(_lblCompactClustering);
			_outerGroupBox.Controls.Add(_lblAlphaNumeric);
			_outerGroupBox.Controls.Add(_lblMemoryDispersion);
			_outerGroupBox.Controls.Add(_lblExecutionVitality);
			_outerGroupBox.Controls.Add(_lblRamAsciiScore);
			_outerGroupBox.Controls.Add(_lblRamNeatness);

			this.Controls.Add(_outerGroupBox);

			// --- WIRE CLICK EVENT ROUTERS REGISTRATION ---
			// Wire the primary master control click entry point
			this.Click += Widget_MouseClickEventTrigger;

			// Recursively register every child control so clicking the canvas, 
			// labels, or groupbox still maps right back to our print script.
			RegisterClickRecursively(_outerGroupBox);
		}

		private void RegisterClickRecursively(Control parent)
		{
			parent.Click += Widget_MouseClickEventTrigger;
			foreach (Control child in parent.Controls)
			{
				RegisterClickRecursively(child);
			}
		}

		/// <summary>
		/// Small private generator helper to keep UI label construction clean and consistent.
		/// </summary>
		private Label CreateScoreLabel(string defaultText, int yPos, Font font, bool isBold)
		{
			return new Label
			{
				Text = defaultText,
				Location = new Point(6, yPos),
				Size = new Size(256, 26),
				Font = isBold ? new Font(font, FontStyle.Bold) : font,
				ForeColor = isBold ? Color.DarkBlue : Color.DimGray, // Visual distinction for master score
				Margin = new Padding(0),
				Padding = new Padding(0),
				TextAlign = ContentAlignment.MiddleLeft
			};
		}

		/// <summary>
		/// Updated single master assignment method. Receives both structural parameters 
		/// and your custom FitnessScore object vectors to refresh interface text rows cleanly.
		/// </summary>
		public void UpdateDisplay(int generationNumber, int genomeSizeInBytes, byte[] genomeData, FitnessScore score)
		{
			_currentCachedScore = score;

			// Ensure ongoing visual simulation threads pause before updating structural labels
			_displayCanvas.StopSimulation();

			// Assign generational baseline records
			_outerGroupBox.Text = $"Generation: {generationNumber}";
			_lblGenomeSize.Text = $"Size Bytes: {genomeSizeInBytes}";

			// --- SAFELY FORMAT AND UPDATE DATA TEXT METRICS FIELDS ---
			// We force standard floating point character lengths ("F1") or clear integer limits 
			// to guarantee that long double numbers don't push label widths off screen.
			_lblFitness.Text = $"Total Fitness: {score.fitness:F1}";
			_lblVisualPresence.Text = $"Visual Presence: {score.visualPresence:F0}";
			_lblBoundedEnvelope.Text = $"Bounded Envelope: {score.boundedEnvelope:F0}";
			_lblActiveErasure.Text = $"Active Erasure: {score.activeErasure:F0}";
			_lblShapeMovement.Text = $"Shape Movement: {score.shapeMovement:F0}";
			_lblShapes.Text = $"Shapes (Depth): {score.shapes:F1}";
			_lblCompactClustering.Text = $"Compact Clustering: {score.compactClustering:F0}";
			_lblAlphaNumeric.Text = $"Alphanumeric Glyphs: {score.alphaNumeric:F0}";
			_lblMemoryDispersion.Text = $"Memory Dispersion: {score.memoryDispersion:F0}";
			_lblExecutionVitality.Text = $"Execution Vitality: {score.executionVitality:F1}";
			_lblRamAsciiScore.Text = $"RAM ASCII Words: {score.ramAsciiScore:F0}";
			_lblRamNeatness.Text = $"RAM Neatness: {score.ramNeatness:F0}";

			// Highlight control frames if a candidate is flagged as passing the render gate perimeter
			if (score.canRender)
			{
				_outerGroupBox.ForeColor = Color.DarkGreen;
			}
			else
			{
				_outerGroupBox.ForeColor = SystemColors.ControlText;
			}

			// Boot the hardware interpreter loop inside our private canvas sub-panel
			_displayCanvas.LoadAndRunGenome(genomeData);
		}

		public void HaltWidgetSimulation()
		{
			_displayCanvas.StopSimulation();
		}

		private void Widget_MouseClickEventTrigger(object sender, EventArgs e)
		{
			_currentCachedScore.DebugPrint(_outerGroupBox.Text);
		}
	}
}
