using System;
using System.Collections.Generic;

namespace GeneticPong
{
	internal class Sketchbook
	{
		public const int Width = 64;
		public const int Height = 64;
		public const int FrameSize = Width * Height;

		private readonly List<byte[]> _recordedFrames;
		public bool IsRecording { get; set; } = false;
		public int RecordedFrameCount => _recordedFrames.Count;

		public Sketchbook()
		{
			_recordedFrames = new List<byte[]>();
		}

		/// <summary>
		/// Captures a snapshot of the current VRAM segment from the habitat.
		/// </summary>
		public void AppendFrame(ReadOnlySpan<byte> currentVram)
		{
			if (!IsRecording) return;

			byte[] frameCopy = new byte[FrameSize];
			currentVram.CopyTo(frameCopy);
			_recordedFrames.Add(frameCopy);
		}

		public IReadOnlyList<byte[]> GetRecordedPlayback() => _recordedFrames;

		public void Clear()
		{
			_recordedFrames.Clear();
		}
	}
}
