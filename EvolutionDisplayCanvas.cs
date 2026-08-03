using System;
using System.Drawing;
using System.Windows.Forms;

namespace GeneticPong
{
	internal class EvolutionDisplayCanvas : Panel
	{
		// Core standalone hardware sandboxed elements isolated inside this panel
		private Habitat _localHabitat;
		private CPU _localCpu;
		private System.Windows.Forms.Timer _frameTimer;

		private byte[]? _activeGenome;
		private int _simulatedFrameCount;

		public bool IsRunning { get { return _activeGenome != null && _localCpu.IsRunning(); } }

		public EvolutionDisplayCanvas()
		{
			// --- WINFORMS GRAPHICS OPTIMIZATIONS ---
			// Activating double-buffering forces the control to draw onto an off-screen surface
			// before flipping it to the window. This gives perfectly smooth, flicker-free rendering.
			this.DoubleBuffered = true;
			this.BackColor = Color.Black;

			_localHabitat = new Habitat();
			_localCpu = new CPU();

			// Set up a native 60Hz internal clock (approx 16ms per frame tick)
			_frameTimer = new System.Windows.Forms.Timer { Interval = 16 };
			_frameTimer.Tick += FrameTimer_Tick;
		}

		/// <summary>
		/// Flashes a new genome blueprint into this display canvas, 
		/// resets the hardware state registers, and boots the live real-time simulation.
		/// </summary>
		public void LoadAndRunGenome(byte[] genome)
		{
			_frameTimer.Stop();

			// Deep clone the array data string to isolate it from genetic thread updates
			_activeGenome = (byte[])genome.Clone();

			// Clear hardware states completely to begin frame 0 execution loop
			_localHabitat.LoadProgram(_activeGenome);
			_localHabitat.ClearEnvironmentState();
			_localCpu.Reset();
			_simulatedFrameCount = 0;

			_frameTimer.Start();
		}

		/// <summary>
		/// Halts the internal rendering loop clock manually.
		/// </summary>
		public void StopSimulation()
		{
			_frameTimer.Stop();
			_activeGenome = null;
		}

		private void FrameTimer_Tick(object? sender, EventArgs e)
		{
			if (_activeGenome == null || !_localCpu.IsRunning())
			{
				_frameTimer.Stop();
				return;
			}

			// 1. INJECT HARDWARE VELOCITY STIMULATIONS (Identical to our Evaluation constraints)
			sbyte p1InputVelocity = (sbyte)(_simulatedFrameCount % 20 < 10 ? 2 : -2);
			sbyte p2InputVelocity = (sbyte)(_simulatedFrameCount % 30 < 15 ? -2 : 2);

			_localHabitat.WriteMemory(Habitat.InputOffset + 1, (byte)p1InputVelocity);
			_localHabitat.WriteMemory(Habitat.InputOffset + 2, (byte)p2InputVelocity);

			// 2. RUN THE COMPLETE HARDWARE TIMING QUOTA FOR THIS ONE FRAME
			int remainingCycles = Habitat.CyclesPerFrame;
			while (remainingCycles > 0 && _localCpu.IsRunning())
			{
				remainingCycles -= _localCpu.ExecuteOneInstruction(_localHabitat);
			}

			// 3. ADVANCE HARDWARE ENVIRONMENT TICK (Flushes VRAM & updates frame input indexes)
			// Note: We pass ref _localCpu so the habitat can wake it up if it halted early!
			_localHabitat.TriggerNativeVsync(ref _localCpu);
			_simulatedFrameCount++;

			// 4. INVALIDATE CONTROL
			// Tells Windows this control needs to be repainted immediately, forcing OnPaint to run.
			this.Invalidate();
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			// Always run base panel paint setup logic first
			base.OnPaint(e);

			Graphics g = e.Graphics;

			// Forces razor-sharp retro block edges instead of blurry bilinear filtering
			g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
			g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;

			// Calculate exact integer scale offsets matching your panel dimensions
			int pixelScaleX = this.Width / 64;
			int pixelScaleY = this.Height / 64;

			using (SolidBrush whiteBrush = new SolidBrush(Color.White))
			{
				for (int y = 0; y < 64; y++)
				{
					for (int x = 0; x < 64; x++)
					{
						// Map 2D pixel projection index directly to our addressable habitat Vram window
						int addr = Habitat.VramOffset + (y * 64) + x;

						if (_localHabitat.ReadMemory(addr) != 0)
						{
							g.FillRectangle(whiteBrush, x * pixelScaleX, y * pixelScaleY, pixelScaleX, pixelScaleY);
						}
					}
				}
			}
		}
	}
}
