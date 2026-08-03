using System;
using System.Drawing;
using System.Windows.Forms;

namespace GeneticPong
{
	internal class EvolutionGenomeWidget : UserControl
	{
		// Visual component references
		private readonly GroupBox _outerGroupBox;
		private readonly EvolutionDisplayCanvas _displayCanvas;
		private readonly Label _lblGenomeSize;

		public EvolutionGenomeWidget()
		{
			// --- CRITICAL BOUNDARY LOCKS ---
			// Forcefully clamping all sizing constraints guarantees that the parent Form layout
			// engine cannot stretch, distort, or pad this user control block on initialization.
			Size designSize = new Size(268, 320);
			this.Size = designSize;
			this.MinimumSize = designSize;
			this.MaximumSize = designSize;

			// Turn off automatic layout changes completely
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
				// Lock the internal containment architecture rigidly so layout loops don't alter sizes
				Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
			};

			// 2. Initialize the Nested Specialty Evolution Canvas Control
			_displayCanvas = new EvolutionDisplayCanvas
			{
				Location = new Point(6, 30),
				Margin = new Padding(0),
				Padding = new Padding(0),
				Size = new Size(256, 256) // Perfect pixel scale (64 * 4 = 256)
			};

			// 3. Initialize the Structural Byte Size Label String
			_lblGenomeSize = new Label
			{
				Text = "Size Bytes:",
				Location = new Point(6, 286), // Stacked cleanly directly below our canvas
				Size = new Size(256, 25),
				Font = new Font("Segoe UI", 9F, FontStyle.Regular),
				Margin = new Padding(0),
				Padding = new Padding(0),
				TextAlign = ContentAlignment.MiddleLeft
			};

			// Nest the sub-elements into the group box container hierarchy
			_outerGroupBox.Controls.Add(_displayCanvas);
			_outerGroupBox.Controls.Add(_lblGenomeSize);

			// Add the master group box layout straight into this user control's control layer
			this.Controls.Add(_outerGroupBox);
		}

		/// <summary>
		/// Single master assignment method to push telemetry parameters and hot-load 
		/// execution frames into this widget container block instantly.
		/// </summary>
		public void UpdateDisplay(int generationNumber, int genomeSizeInBytes, byte[] genomeData)
		{
			// Ensure any ongoing visual frames pause before updating structural labels
			_displayCanvas.StopSimulation();

			// Safely assign data parameters cleanly across our control interfaces
			_outerGroupBox.Text = $"Generation: {generationNumber}";
			_lblGenomeSize.Text = $"Size Bytes: {genomeSizeInBytes}";

			// Boot the hardware interpreter loop inside our private canvas sub-panel
			_displayCanvas.LoadAndRunGenome(genomeData);
		}

		/// <summary>
		/// Explicit clean call wrapper to turn off execution clocks if you destroy or switch panels.
		/// </summary>
		public void HaltWidgetSimulation()
		{
			_displayCanvas.StopSimulation();
		}
	}
}
