using System.Diagnostics;

namespace GeneticPong
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

		/// <summary>
		///  Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

		#region Windows Form Designer generated code

		/// <summary>
		///  Required method for Designer support - do not modify
		///  the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			evolutionGenomeWidget1 = new EvolutionGenomeWidget();
			evolutionGenomeWidget2 = new EvolutionGenomeWidget();
			evolutionGenomeWidget3 = new EvolutionGenomeWidget();
			evolutionGenomeWidget4 = new EvolutionGenomeWidget();
			evolutionGenomeWidget5 = new EvolutionGenomeWidget();
			evolutionGenomeWidget6 = new EvolutionGenomeWidget();
			SuspendLayout();
			// 
			// evolutionGenomeWidget1
			// 
			evolutionGenomeWidget1.BackColor = Color.Transparent;
			evolutionGenomeWidget1.Location = new Point(9, 9);
			evolutionGenomeWidget1.Margin = new Padding(0);
			evolutionGenomeWidget1.MaximumSize = new Size(268, 320);
			evolutionGenomeWidget1.MinimumSize = new Size(268, 320);
			evolutionGenomeWidget1.Name = "evolutionGenomeWidget1";
			evolutionGenomeWidget1.Size = new Size(268, 320);
			evolutionGenomeWidget1.TabIndex = 3;
			// 
			// evolutionGenomeWidget2
			// 
			evolutionGenomeWidget2.BackColor = Color.Transparent;
			evolutionGenomeWidget2.Location = new Point(277, 9);
			evolutionGenomeWidget2.Margin = new Padding(0);
			evolutionGenomeWidget2.MaximumSize = new Size(268, 320);
			evolutionGenomeWidget2.MinimumSize = new Size(268, 320);
			evolutionGenomeWidget2.Name = "evolutionGenomeWidget2";
			evolutionGenomeWidget2.Size = new Size(268, 320);
			evolutionGenomeWidget2.TabIndex = 4;
			// 
			// evolutionGenomeWidget3
			// 
			evolutionGenomeWidget3.BackColor = Color.Transparent;
			evolutionGenomeWidget3.Location = new Point(545, 9);
			evolutionGenomeWidget3.Margin = new Padding(0);
			evolutionGenomeWidget3.MaximumSize = new Size(268, 320);
			evolutionGenomeWidget3.MinimumSize = new Size(268, 320);
			evolutionGenomeWidget3.Name = "evolutionGenomeWidget3";
			evolutionGenomeWidget3.Size = new Size(268, 320);
			evolutionGenomeWidget3.TabIndex = 5;
			// 
			// evolutionGenomeWidget4
			// 
			evolutionGenomeWidget4.BackColor = Color.Transparent;
			evolutionGenomeWidget4.Location = new Point(813, 9);
			evolutionGenomeWidget4.Margin = new Padding(0);
			evolutionGenomeWidget4.MaximumSize = new Size(268, 320);
			evolutionGenomeWidget4.MinimumSize = new Size(268, 320);
			evolutionGenomeWidget4.Name = "evolutionGenomeWidget4";
			evolutionGenomeWidget4.Size = new Size(268, 320);
			evolutionGenomeWidget4.TabIndex = 6;
			// 
			// evolutionGenomeWidget5
			// 
			evolutionGenomeWidget5.BackColor = Color.Transparent;
			evolutionGenomeWidget5.Location = new Point(1081, 9);
			evolutionGenomeWidget5.Margin = new Padding(0);
			evolutionGenomeWidget5.MaximumSize = new Size(268, 320);
			evolutionGenomeWidget5.MinimumSize = new Size(268, 320);
			evolutionGenomeWidget5.Name = "evolutionGenomeWidget5";
			evolutionGenomeWidget5.Size = new Size(268, 320);
			evolutionGenomeWidget5.TabIndex = 7;
			// 
			// evolutionGenomeWidget6
			// 
			evolutionGenomeWidget6.BackColor = Color.Transparent;
			evolutionGenomeWidget6.Location = new Point(1349, 9);
			evolutionGenomeWidget6.Margin = new Padding(0);
			evolutionGenomeWidget6.MaximumSize = new Size(268, 320);
			evolutionGenomeWidget6.MinimumSize = new Size(268, 320);
			evolutionGenomeWidget6.Name = "evolutionGenomeWidget6";
			evolutionGenomeWidget6.Size = new Size(268, 320);
			evolutionGenomeWidget6.TabIndex = 8;
			// 
			// Form1
			// 
			AutoScaleDimensions = new SizeF(10F, 25F);
			AutoScaleMode = AutoScaleMode.Font;
			ClientSize = new Size(1624, 917);
			Controls.Add(evolutionGenomeWidget6);
			Controls.Add(evolutionGenomeWidget5);
			Controls.Add(evolutionGenomeWidget4);
			Controls.Add(evolutionGenomeWidget3);
			Controls.Add(evolutionGenomeWidget2);
			Controls.Add(evolutionGenomeWidget1);
			Name = "Form1";
			Text = "Form1";
			ResumeLayout(false);
		}

		#endregion
		private EvolutionGenomeWidget evolutionGenomeWidget1;
		private EvolutionGenomeWidget evolutionGenomeWidget2;
		private EvolutionGenomeWidget evolutionGenomeWidget3;
		private EvolutionGenomeWidget evolutionGenomeWidget4;
		private EvolutionGenomeWidget evolutionGenomeWidget5;
		private EvolutionGenomeWidget evolutionGenomeWidget6;
	}
}
