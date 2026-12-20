#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GearGrid.Solver.Unity
{
    public class StageSolutionDatabase : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public StageData stage;
            public string moves;
            public int minMoves;
            public int expandedStates;
        }

        public List<Entry> entries = new List<Entry>();

        public bool TryGet(StageData stage, out Entry e)
        {
            e = entries.Find(entry => entry != null && entry.stage == stage);
            return e != null;
        }
    }
}
#endif
