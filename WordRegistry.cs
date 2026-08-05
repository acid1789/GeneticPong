using System;
using System.Collections.Generic;

namespace GeneticPong
{
	internal static class WordRegistry
	{
		// Thread-safe, case-insensitive global word container
		public static readonly HashSet<string> EnglishWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
            // Target Game Keywords
            "PONG", "PLAY", "GAME", "SCORE", "BALL", "PLAYER", "START", "HI", "WIN", "LOSE", "YES", "NO", "CANCEL",
            
            // Common Primitives / Numbers
            "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE", "ZERO",
            
            // Short English Foundation Words
            "THE", "AND", "FOR", "YOU", "SAY", "GET", "RUN", "OUT", "NEW", "SET", "CPU", "RAM"
		};
	}
}
