using System;
using Evolution.Genetics;

namespace Evolution.Mutation
{
    public sealed class Cocoon
    {
        private readonly Genome genome;
        public bool IsActive { get; private set; }
        public string ActiveGene { get; private set; }
        public Cocoon(Genome genome) { this.genome = genome ?? throw new ArgumentNullException(nameof(genome)); }
        public void Enter() { IsActive = true; }
        public bool TryEvolve(string geneId)
        {
            if (!IsActive || !genome.Contains(geneId)) return false;
            ActiveGene = geneId;
            IsActive = false;
            return true;
        }
        public void Cancel() { IsActive = false; }
    }
}
