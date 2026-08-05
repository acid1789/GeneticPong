using System.Diagnostics;

namespace GeneticPong
{
    public partial class Form1 : Form
    {
		private readonly EvolutionEngine _engine;

		private List<EvolutionGenomeWidget> _widgets;
		private int _nextWidgetIndex = 0;

		private GenerationReportArgs _previousReport = null;

		public Form1()
        {
            InitializeComponent();

			_widgets = new List<EvolutionGenomeWidget>
			{
				evolutionGenomeWidget1,
				evolutionGenomeWidget2,
				evolutionGenomeWidget3,
				evolutionGenomeWidget4,
				evolutionGenomeWidget5,
				evolutionGenomeWidget6
			};

			_engine = new EvolutionEngine();

			// Wire the completion event directly to our Debug output printer
			_engine.OnGenerationComplete += Engine_OnGenerationComplete;


			// Trigger the background processing instantly on initialization
			InitializeEvolutionProcess();
		}
		private void InitializeEvolutionProcess()
		{
			Debug.WriteLine("==================================================");
			Debug.WriteLine("  INITIALIZING ENGINE ON APP STARTUP               ");
			Debug.WriteLine("==================================================");

			// Task.Run offloads the infinite execution loops immediately 
			// so the WinForm initializes instantly without freezing the VS debugger host.
			Task.Run(() =>
			{
				// Start a processing run for 100 generations
				_engine.RunEvolution(10000);
			});
		}

		private void Engine_OnGenerationComplete(object? sender, GenerationReportArgs e)
		{
			if (this.InvokeRequired)
			{
				this.Invoke(new Action(() => Engine_OnGenerationComplete(sender, e)));
				return;
			}

			Debug.WriteLine($"[Gen {e.Generation}] Top Score: {e.BestScore.fitness:F1} | Size: {e.BestGenomeSize} bytes");

			if (e.BestScore.canRender)
			{
				bool drawThisOne = true;
				if (_previousReport != null)
				{
					if (_previousReport.BestGenomeSize == e.BestGenomeSize && _previousReport.BestScore.fitness == e.BestScore.fitness)
					{
						drawThisOne = false;
					}
				}

				if (drawThisOne)
				{
					// Load the best genome into the next available widget
					_widgets[_nextWidgetIndex].UpdateDisplay(e.Generation, e.BestGenomeSize, e.BestGenomeData, e.BestScore);
					_nextWidgetIndex++;
					if (_nextWidgetIndex >= _widgets.Count)
					{
						_nextWidgetIndex = 0;
					}
				}
			}
		}

	}
}
