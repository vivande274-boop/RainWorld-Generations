using System.Collections.Generic;

namespace Generations
{
    // Include self so the same intersection also catches direct ancestors.
    internal sealed class Lineage
    {
        private readonly Dictionary<string, string[]> parents = new Dictionary<string, string[]>();

        public void Add(string child, string a, string b)
        {
            if (!string.IsNullOrEmpty(child)) parents[child] = new[] { a, b };
        }

        private void Collect(string id, int depth, HashSet<string> result)
        {
            if (string.IsNullOrEmpty(id)) return;
            result.Add(id);
            if (depth == 0 || !parents.TryGetValue(id, out var pair)) return;
            foreach (string parent in pair) Collect(parent, depth - 1, result);
        }

        public bool Related(string a, string b)
        {
            if (a == b) return true;
            if (parents.Count == 0) return false;
            var left = new HashSet<string>();
            var right = new HashSet<string>();
            Collect(a, 3, left);
            Collect(b, 3, right);
            return left.Overlaps(right);
        }
    }
}
