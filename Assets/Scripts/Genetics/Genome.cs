using System;
using System.Collections.Generic;

namespace Evolution.Genetics
{
    public sealed class Genome
    {
        private readonly HashSet<string> collected = new HashSet<string>(StringComparer.Ordinal);
        public bool Collect(string geneId)
        {
            if (string.IsNullOrWhiteSpace(geneId)) throw new ArgumentException("Gene ID is required", nameof(geneId));
            return collected.Add(geneId);
        }
        public bool Contains(string geneId) => collected.Contains(geneId);
        public string[] Snapshot() { var result = new string[collected.Count]; collected.CopyTo(result); return result; }
    }
}
