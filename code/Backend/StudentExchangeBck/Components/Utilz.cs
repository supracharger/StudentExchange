/*
 FirstUpper():
    Changes words in a sentenence (Split by ' ') to first upper.
    'hello world' --> 'Hello World'

 ToMtn():
    Converts DateTime UTC to Mountain Standard Time.
    If no args: it uses current UTC time
 */

using System.Collections.Immutable;
using System.Numerics;

namespace StudentExchangeBck
{
    public static class Utilz
    {//toolbox of small helper functions
        //transpose flips rows into columns
        public static IEnumerable<List<T>> Transpose<T>(IEnumerable<IEnumerable<T>> source) =>
            source.SelectMany(inner => inner.Select((item, index) => new { item, index }))
            .GroupBy(i => i.index, i => i.item).Select(g => g.ToList());

        public static readonly IDictionary<string, string> _stopWords
            = "a an the and or but in on at of to for is are was were be".Split()
            .ToImmutableDictionary(s => FirstUpper(s), s => s.ToLower());

        public static string FirstUpper(string txt, bool ignoreStopWords = false)
        {//FirstUpper lowercases everything after the first letter
            var split = txt.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < split.Length; i++)
            {
                var w = split[i];
                if (w.Length >= 2)
                    split[i] = w.ToUpper().Substring(0, 1) + w.ToLower().Substring(1);
                else if (w.Length == 1)
                    split[i] = w.ToUpper();
            }

            if (ignoreStopWords)
                for (int i = 1; i < split.Length; i++)  //i=1: if 1st word is a stop word ignore it.
                    if (_stopWords.TryGetValue(split[i], out var stop))
                        split[i] = stop;

            return string.Join(' ', split);
        }

        static readonly TimeZoneInfo _mountainZone = TimeZoneInfo.FindSystemTimeZoneById("Mountain Standard Time");

        public static DateTime ToMtn(DateTime? utc = null)
        {//convert to MTN time
            if (utc == null) utc = DateTime.UtcNow;
            return TimeZoneInfo.ConvertTimeFromUtc(utc.Value, _mountainZone);
        }

        /// <summary>
        /// Levenshtein Edit Distance Algorithm.
        /// </summary>
        /// <param name="a">word 'a' to compare with word 'b'.</param>
        /// <param name="b">word 'b' to compare with word 'a'.</param>
        /// <returns>Edit Distance</returns>
        public static int LevenshteinEditDistance(string a_, string b_)
        {
            var a = a_.ToCharArray();
            var b = b_.ToCharArray();
            var alen = a.Length + 1;
            var blen = b.Length + 1;
            var dist = new int[alen * blen];
            // Init Delete all from 'b'
            for (int i = 0; i < alen; i++)
                dist[i * blen] = i;
            // Init Insert all from 'a'
            for (int j = 0; j < blen; j++)
                dist[j] = j;
            // Bottom Up Loop word 'a'
            for (int I = 1; I < alen; I++)
                // Bottom Up Loop word 'b'
                for (int J = 1; J < blen; J++)
                {
                    // if equal: no cost. else cost of 1 to replace
                    var cost = (a[I - 1] == b[J - 1]) ? 0 : 1;
                    // Minimum edit dist for row & col
                    dist[I * blen + J] = Math.Min(
                        dist[I * blen + J - 1] + 1,                 // Insert cost
                        Math.Min(
                            dist[(I - 1) * blen + J] + 1,           // Delete cost
                            dist[(I - 1) * blen + J - 1] + cost     // Replace cost
                        )
                    );
                }
            return dist[dist.Length - 1];
        }

        public static int MaxSubString(string text, string find)
        {
            if (text.Length == 0 || find.Length == 0)
                return 0;

            // Use the shorter string for the array.
            if (text.Length < find.Length)
                (text, find) = (find, text);

            var lengths = new int[find.Length + 1];
            int max = 0;

            foreach (char c in text)
            {
                for (int j = find.Length; j >= 1; j--)
                {
                    lengths[j] = c == find[j - 1] ? lengths[j - 1] + 1 : 0;
                    max = Math.Max(max, lengths[j]);
                }

                if (max == find.Length)
                    return max;
            }

            return max;
        }

        public static T QuickSelect<T>(T[] ls, int k) where T : INumber<T>
        {
            if (k < 0 || k >= ls.Length) throw new Exception($"k({k}) < 0 || k>=ls.Length({ls.Length})");
            return KthSmallest(ls, k);      // Good with duplicates
            //SubQuickSelect(ls, k, 0, ls.Length - 1);
            //return ls[k];
        }

        /// <summary>
        /// CHATGPT: Helps when a lot of duplicates exist
        /// Returns the k-th smallest element (0-based) in-place using 3-way QuickSelect.
        /// Average O(n). Great when duplicates exist.
        /// </summary>
        static T KthSmallest<T>(T[] a, int k) where T : INumber<T>
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if ((uint)k >= (uint)a.Length) throw new ArgumentOutOfRangeException(nameof(k));

            int lo = 0, hi = a.Length - 1;

            while (true)
            {
                // Small ranges: just sort locally (reduces overhead and avoids worst-case corner cases)
                if (hi - lo <= 32)
                {
                    Array.Sort(a, lo, hi - lo + 1);
                    return a[k];
                }

                // Random pivot to avoid adversarial data patterns
                int pivotIndex = Random.Shared.Next(lo, hi + 1);
                T pivot = a[pivotIndex];

                // 3-way partition:
                // [lo..lt-1] < pivot
                // [lt..i-1] == pivot
                // [gt+1..hi] > pivot
                int lt = lo, i = lo, gt = hi;

                while (i <= gt)
                {
                    var v = a[i];
                    //int c = cmp.Compare(a[i], pivot);
                    if (v < pivot)
                    {
                        (a[lt], a[i]) = (a[i], a[lt]);
                        lt++; i++;
                    }
                    else if (v > pivot)
                    {
                        (a[gt], a[i]) = (a[i], a[gt]);
                        gt--;
                    }
                    else
                        i++;
                }

                // Now decide which region contains k
                if (k < lt)
                    hi = lt - 1;
                else if (k > gt)
                    lo = gt + 1;
                else
                    // k is in the == pivot block
                    return a[k];
            }
        }

        public static int Search(string[] search, string[] tx, Dictionary<(string, string), int>? cache = null)
        {
            if (search.Length == 0 || tx.Length == 0)
                return int.MaxValue;

            cache ??= new Dictionary<(string, string), int>();

            int score = 0;
            int previous = -1;

            for (int i = 0; i < search.Length; i++)
            {
                int best = int.MaxValue;
                int bestIndex = -1;

                for (int j = 0; j < tx.Length; j++)
                {
                    var s = search[i];
                    var t = tx[j];

                    var k = string.CompareOrdinal(s, t) <= 0 ? (s, t) : (t, s);
                    if (!cache.TryGetValue(k, out var d))
                    {
                        var d0 = LevenshteinEditDistance(s, t);
                        var d2 = Math.Min(s.Length, t.Length) - MaxSubString(s, t);
                        d = d0 + 3 * d2;
                        cache.Add(k, d);
                    }

                    if (d < best)
                    {
                        best = d;
                        bestIndex = j;

                        // Can't improve upon an exact match.
                        if (d == 0)
                            break;
                    }
                }


                var score2 = 1;
                if (previous >= 0)
                {
                    if (bestIndex < previous)
                        score2 += previous - bestIndex;
                    else if (bestIndex > previous + 1)
                        score2 += bestIndex - previous - 1;
                }

                // Character-level matching cost
                score += (best + 1) * score2;

                previous = bestIndex;
            }

            // Penalize missing title words
            score += Math.Max(0, search.Length - tx.Length) * 2;

            return score;
        }

        public static int SearchBasic(string[] search, string[] tx)
        {
            if (search.Length == 0 || tx.Length == 0)
                return int.MaxValue;

            int score = 0;
            int previous = -1;

            var txd = new Dictionary<string, List<int>>(tx.Length);

            for (int i = 0; i < tx.Length; i++)
            {
                if (!txd.TryGetValue(tx[i], out var positions))
                {
                    positions = new List<int>();
                    txd.Add(tx[i], positions);
                }

                positions.Add(i);
            }

            var used = new bool[tx.Length];

            for (int i = 0; i < search.Length; i++)
            {
                if (!txd.TryGetValue(search[i], out var positions))
                {
                    score += 2;
                    continue;
                }

                int bestIndex = -1;
                int bestPenalty = int.MaxValue;

                foreach (var pos in positions)
                {
                    if (used[pos])
                        continue;

                    int penalty = 0;

                    if (previous >= 0)
                    {
                        if (pos < previous)
                            penalty = previous - pos;
                        else if (pos > previous + 1)
                            penalty = pos - previous - 1;
                    }

                    if (penalty < bestPenalty)
                    {
                        bestPenalty = penalty;
                        bestIndex = pos;

                        if (penalty == 0)
                            break;
                    }
                }

                // All occurrences already used.
                if (bestIndex < 0)
                {
                    score += 2;
                    continue;
                }

                used[bestIndex] = true;

                score += 1 + bestPenalty;
                previous = bestIndex;
            }

            // Penalize missing title words.
            score += Math.Max(0, search.Length - tx.Length) * 2;

            return score;
        }
    }
}