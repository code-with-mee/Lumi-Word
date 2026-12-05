using System;
using System.Collections.Generic;

namespace Lumi.Data
{
    /// <summary>One puzzle: a clue and the word it describes (F-H1).</summary>
    [Serializable]
    public sealed class WordEntry
    {
        public string id;
        public string lang;
        public int rank;
        public string answer;
        public string clue;
        public string fact;
        /// <summary>Answer split into tiles: letters (EN/FR/ES) or Khmer clusters/syllables.</summary>
        public List<string> tiles = new();
    }
}
