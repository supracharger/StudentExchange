namespace StudentExchangeBck
{
    public static class Search
    {
        const int cutoff = 2000;
        static readonly HashSet<string> _stopWords
            = "a an the and or but in on at of to for is are was were be".Split().ToHashSet();

        public static int[] FindIndexs(string search_, List<object> titles_)
        {
            var search = search_.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                    .Where(w => !_stopWords.Contains(w)).ToArray();
            var titles = titles_.Select(s =>
            {
                var sp = ((string)s).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return sp.Where(w => !_stopWords.Contains(w)).ToArray();
            }).ToArray();

            var ii = (search.Length != 0) ? Enumerable.Range(0, titles.Length).ToArray()
                        : new int[0];

            var cache = new Dictionary<(string, string), int>();
            Dictionary<(string, string), int>? cacheSub = null;

            // Rank all listings cheaply first.
            if (ii.Length > cutoff)
            {
                // Rank all listings cheaply first.
                ii = ii.OrderBy(i =>
                {
                    var t = titles[i];
                    return (t.Length != 0) ? SearchBasic(search, t)
                        : int.MaxValue;
                })
                .ThenBy(i => i)
                .Take(cutoff * 2)
                .ToArray();

                // Rank using MaxSubstring
                cacheSub = new Dictionary<(string, string), int>();
                ii = ii.OrderBy(i =>
                {
                    var t = titles[i];
                    return (t.Length != 0) ? SearchIn(search, t, false, null, cacheSub)
                        : int.MaxValue;
                })
                .ThenBy(i => i)
                .Take(cutoff)
                .ToArray();
            }

            // Apply fuzzy scoring to the strongest
            // Rank using LevenshteinEditDistance & MaxSubstring
            var scores = ii.Select(i =>
            {
                var t = titles[i];
                return (t.Length != 0) ? (float)SearchIn(search, t, true, cache, cacheSub)
                    : float.PositiveInfinity;
            }).ToArray();
            ii = ii.Where(i => !float.IsInfinity(scores[i])).ToArray();
            if (ii.Length != scores.Length)
                scores = ii.Select(i => scores[i]).ToArray();
            if (ii.Length != 0)
                ii = CropSearch(ii, scores)
                        .OrderBy(i => scores[i])
                        .ThenBy(i => i)
                        .ToArray();

            return ii;
        }

        static int[] CropSearch(int[] idx, float[] scores, float pct = 0.05f)
        {
            Func<float[], float, float> ModifiedStd = (s, a) => s.Select(v => Math.Abs(v - a)).Average();

            var cut = Math.Min(Math.Max((int)Math.Round(pct * scores.Length), Math.Min(1, scores.Length - 1)), scores.Length - 1);
            var sudosort = scores.ToArray();
            Utilz.QuickSelect(sudosort, cut);
            sudosort = sudosort.Take(cut + 1).ToArray();

            var avg = sudosort.Average();
            var std = ModifiedStd(sudosort, avg);
            if (std != 0)
                scores = scores.Select(v => v / std).ToArray();

            var min = scores.Min() * 2;
            return idx.Where(i => scores[i] <= min).ToArray();
        }

        static int SearchIn(string[] search, string[] tx, bool runLeven, Dictionary<(string, string), int>? cache = null,
                            Dictionary<(string, string), int>? cacheSub = null)
        {
            if (search.Length == 0 || tx.Length == 0)
                return int.MaxValue;

            var cashNotNull = cache != null;
            var cashSubNotNull = cacheSub != null;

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
                    var d = -1;
                    if ((cashNotNull && !cache!.TryGetValue(k, out d)) || d == -1)
                    {
                        var d0 = runLeven ? Utilz.LevenshteinEditDistance(s, t)
                                    : 0;
                        var d2 = -1;
                        if ((cashSubNotNull && !cacheSub!.TryGetValue(k, out d2)) || d2 == -1)
                        {
                            d2 = Math.Min(s.Length, t.Length) - Utilz.MaxSubString(s, t);
                            if (!runLeven && cashSubNotNull)
                                cacheSub!.Add(k, d2);
                        }
                        d = d0 + 3 * d2;
                        if (cashNotNull)
                            cache!.Add(k, d);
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

        static int SearchBasic(string[] search, string[] tx)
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
