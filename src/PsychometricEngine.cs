using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace OpenCTT
{
    public static class PsychometricEngine
    {
        public static double PearsonCorrelation(double[] x, double[] y)
        {
            int n = x.Length;
            if (n < 2) return double.NaN;
            double sumX = 0, sumY = 0;
            for (int i = 0; i < n; i++) { sumX += x[i]; sumY += y[i]; }
            double mx = sumX / n, my = sumY / n;
            double num = 0, dx = 0, dy = 0;
            for (int i = 0; i < n; i++)
            {
                double a = x[i] - mx, b = y[i] - my;
                num += a * b;
                dx += a * a;
                dy += b * b;
            }
            if (dx == 0 || dy == 0) return double.NaN;
            return num / Math.Sqrt(dx * dy);
        }

        private static double NormInv(double p)
        {
            if (p <= 0.0 || p >= 1.0) return double.NaN;
            double a1 = -3.969683028665376e+01, a2 =  2.209460984245205e+02, a3 = -2.759285104469687e+02;
            double a4 =  1.383577518672690e+02, a5 = -3.066479806614716e+01, a6 =  2.506628277459239e+00;
            double b1 = -5.447609879822406e+01, b2 =  1.615858368580409e+02, b3 = -1.556989798598866e+02;
            double b4 =  6.680131188771972e+01, b5 = -1.328068155288572e+01;
            double c1 = -7.784894002430293e-03, c2 = -3.223964580411365e-01, c3 = -2.400758277161838e+00;
            double c4 = -2.549732539343734e+00, c5 =  4.374664141464968e+00, c6 =  2.938163982698783e+00;
            double d1 =  7.784695709041462e-03, d2 =  3.224671290700398e-01, d3 =  2.445134137142996e+00;
            double d4 =  3.754408661907416e+00;
            double pLow = 0.02425, pHigh = 1.0 - pLow;
            double q, r;
            if (p < pLow)
            {
                q = Math.Sqrt(-2.0 * Math.Log(p));
                return (((((c1 * q + c2) * q + c3) * q + c4) * q + c5) * q + c6) / ((((d1 * q + d2) * q + d3) * q + d4) * q + 1.0);
            }
            if (p <= pHigh)
            {
                q = p - 0.5; r = q * q;
                return (((((a1 * r + a2) * r + a3) * r + a4) * r + a5) * r + a6) * q / (((((b1 * r + b2) * r + b3) * r + b4) * r + b5) * r + 1.0);
            }
            q = Math.Sqrt(-2.0 * Math.Log(1.0 - p));
            return -(((((c1 * q + c2) * q + c3) * q + c4) * q + c5) * q + c6) / ((((d1 * q + d2) * q + d3) * q + d4) * q + 1.0);
        }

        private static double NormPdf(double z)
        {
            return Math.Exp(-0.5 * z * z) / Math.Sqrt(2.0 * Math.PI);
        }

        public static double CalcBiserial(double rpbis, double p)
        {
            if (double.IsNaN(rpbis) || p <= 0.0 || p >= 1.0) return double.NaN;
            double z = NormInv(p);
            double y = NormPdf(z);
            if (y == 0.0 || double.IsNaN(y)) return double.NaN;
            double val = rpbis * Math.Sqrt(p * (1.0 - p)) / y;
            return Math.Max(-1.0, Math.Min(1.0, val));
        }

        private static double MeanOf(IList<double> arr)
        {
            if (arr.Count == 0) return double.NaN;
            double s = 0;
            for (int i = 0; i < arr.Count; i++) s += arr[i];
            return s / arr.Count;
        }

        private static double SampleVariance(IList<double> arr)
        {
            int n = arr.Count;
            if (n < 2) return 0;
            double m = MeanOf(arr);
            double ss = 0;
            for (int i = 0; i < n; i++) { double d = arr[i] - m; ss += d * d; }
            return ss / (n - 1);
        }

        private static double PopVariance(IList<double> arr)
        {
            int n = arr.Count;
            if (n < 1) return 0;
            double m = MeanOf(arr);
            double ss = 0;
            for (int i = 0; i < n; i++) { double d = arr[i] - m; ss += d * d; }
            return ss / n;
        }

        private static double ComputeAlpha(List<double> itemVars, double totalVar)
        {
            int k = itemVars.Count;
            if (k < 2 || totalVar <= 0) return double.NaN;
            double sumV = 0;
            for (int j = 0; j < k; j++) sumV += itemVars[j];
            return ((double)k / (k - 1)) * (1.0 - sumV / totalVar);
        }

        private static double SpearmanBrown(double r)
        {
            if (double.IsNaN(r) || (1.0 + r) == 0.0) return double.NaN;
            return (2.0 * r) / (1.0 + r);
        }

        private static double CalcRpbisWithMode(double[] indicator, double[] targetScores, FormulaMode mode)
        {
            double r = PearsonCorrelation(indicator, targetScores);
            if (double.IsNaN(r)) return double.NaN;
            if (mode == FormulaMode.ClassicCorrected && indicator.Length > 1)
            {
                double n = indicator.Length;
                return Math.Max(-1.0, Math.Min(1.0, r * Math.Sqrt(n / (n - 1.0))));
            }
            return r;
        }

        private static List<string> InferOptionSet(string pref, string key, List<string> observed)
        {
            HashSet<string> obs = new HashSet<string>();
            foreach (string v in observed)
                if (v != "__OMIT__" && v != "__NOTADMIN__") obs.Add(v);
            if (!string.IsNullOrEmpty(key)) obs.Add(key);

            if (pref == "ABCD") return new List<string> { "A", "B", "C", "D" };
            if (pref == "ABCDE") return new List<string> { "A", "B", "C", "D", "E" };
            if (pref == "1234") return new List<string> { "1", "2", "3", "4" };
            if (pref == "12345") return new List<string> { "1", "2", "3", "4", "5" };
            if (pref == "observed") return obs.OrderBy(s => s, StringComparer.Ordinal).ToList();

            List<string> arr = obs.ToList();
            if (arr.Count > 0 && arr.All(v => Regex.IsMatch(v, @"^[A-E]$")))
            {
                int maxC = 68; // at least D
                foreach (string v in arr) if (v[0] > maxC) maxC = v[0];
                List<string> res = new List<string>();
                for (int c = 65; c <= maxC; c++) res.Add(((char)c).ToString());
                return res;
            }
            if (arr.Count > 0 && arr.All(v => Regex.IsMatch(v, @"^[1-5]$")))
            {
                int maxD = 4;
                foreach (string v in arr) { int d = int.Parse(v); if (d > maxD) maxD = d; }
                List<string> res = new List<string>();
                for (int d = 1; d <= maxD; d++) res.Add(d.ToString());
                return res;
            }
            return arr.OrderBy(s => s, StringComparer.Ordinal).ToList();
        }

        public static AnalysisResult Analyze(ParsedDataset ds, AnalysisConfig config, string runTitle)
        {
            int N = ds.Respondents.Count;
            int K = ds.ItemNames.Count;
            bool isMC = (ds.Mode == AnalysisMode.MultipleChoice || ds.Mode == AnalysisMode.ClassicHeader);

            if (N < 3) throw new Exception("Minimal diperlukan 3 peserta untuk melakukan analisis butir soal.");
            if (K < 2) throw new Exception("Minimal diperlukan 2 butir soal untuk analisis reliabilitas.");

            List<bool> isScored = (ds.ScoredList != null && ds.ScoredList.Count == K)
                ? ds.ScoredList
                : Enumerable.Repeat(true, K).ToList();

            List<int> scoredIndices = new List<int>();
            for (int j = 0; j < K; j++) if (isScored[j]) scoredIndices.Add(j);
            int KScored = scoredIndices.Count;
            if (KScored < 2) throw new Exception("Minimal diperlukan 2 soal bertanda Y (Scored).");

            int?[,] scores = new int?[N, K];
            string[,] rawNorm = new string[N, K];
            int[] totalScores = new int[N];
            double[] totalScoresD = new double[N];
            int[] omitCountsResp = new int[N];

            for (int i = 0; i < N; i++)
            {
                int tot = 0, omits = 0;
                var resp = ds.Respondents[i];
                for (int j = 0; j < K; j++)
                {
                    string cell = (j < resp.Responses.Count ? (resp.Responses[j] ?? "") : "").Trim().ToUpperInvariant();
                    if (cell == "__NOTADMIN__")
                    {
                        rawNorm[i, j] = "__NOTADMIN__";
                        scores[i, j] = null;
                    }
                    else if (cell == "" || cell == "-" || cell == "NA" || cell == "NULL" || cell == "__OMIT__")
                    {
                        rawNorm[i, j] = "__OMIT__";
                        scores[i, j] = 0;
                        omits++;
                    }
                    else if (isMC)
                    {
                        rawNorm[i, j] = cell;
                        string key = (j < ds.Keys.Count ? (ds.Keys[j] ?? "") : "").Trim().ToUpperInvariant();
                        scores[i, j] = (key.Length > 0 && cell == key) ? 1 : 0;
                    }
                    else
                    {
                        rawNorm[i, j] = cell;
                        double num;
                        if (!double.TryParse(cell.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out num) || (num != 0 && num != 1))
                            throw new Exception(string.Format("Nilai tidak valid pada peserta '{0}', soal '{1}': '{2}'. Mode Biner hanya menerima 0 atau 1.", resp.Id, ds.ItemNames[j], cell));
                        scores[i, j] = (int)num;
                    }
                    if (isScored[j] && scores[i, j].HasValue) tot += scores[i, j].Value;
                }
                totalScores[i] = tot;
                totalScoresD[i] = tot;
                omitCountsResp[i] = omits;
            }

            double totalMean = MeanOf(totalScoresD);
            double totalVarPop = PopVariance(totalScoresD);
            double totalVarSample = SampleVariance(totalScoresD);
            double totalVar = (config.FormulaMode == FormulaMode.ClassicUncorrected) ? totalVarPop : totalVarSample;
            double totalSD = Math.Sqrt(totalVar);

            int[] sortedAsc = (int[])totalScores.Clone();
            Array.Sort(sortedAsc);
            int totalMin = sortedAsc[0];
            int totalMax = sortedAsc[N - 1];
            double totalMedian = (N % 2 == 1) ? sortedAsc[N / 2] : (sortedAsc[N / 2 - 1] + sortedAsc[N / 2]) / 2.0;

            double m3 = 0, m4 = 0;
            for (int i = 0; i < N; i++)
            {
                double d = totalScoresD[i] - totalMean;
                m3 += d * d * d;
                m4 += d * d * d * d;
            }
            double skew = totalVarPop > 0 ? (m3 / N) / Math.Pow(totalVarPop, 1.5) : double.NaN;
            double kurtosis = totalVarPop > 0 ? (m4 / N) / (totalVarPop * totalVarPop) - 3.0 : double.NaN;

            List<double> scoredItemVars = new List<double>();
            foreach (int j in scoredIndices)
            {
                double[] col = new double[N];
                for (int i = 0; i < N; i++) col[i] = scores[i, j].HasValue ? scores[i, j].Value : 0;
                scoredItemVars.Add((config.FormulaMode == FormulaMode.ClassicUncorrected || config.FormulaMode == FormulaMode.ClassicCorrected)
                    ? PopVariance(col) : SampleVariance(col));
            }

            double alpha = ComputeAlpha(scoredItemVars, totalVar);
            double sem = (!double.IsNaN(alpha) && alpha <= 1.0) ? totalSD * Math.Sqrt(Math.Max(0.0, 1.0 - alpha)) : double.NaN;

            // Split-Half Reliabilities
            int halfMid = KScored / 2;
            double[] firstHalf = new double[N], lastHalf = new double[N];
            double[] oddHalf = new double[N], evenHalf = new double[N];
            for (int i = 0; i < N; i++)
            {
                for (int pos = 0; pos < KScored; pos++)
                {
                    int j = scoredIndices[pos];
                    double s = scores[i, j].HasValue ? scores[i, j].Value : 0;
                    if (pos < halfMid) firstHalf[i] += s; else lastHalf[i] += s;
                    if (pos % 2 == 0) oddHalf[i] += s; else evenHalf[i] += s;
                }
            }
            double splitFL = PearsonCorrelation(firstHalf, lastHalf);
            double sbFL = SpearmanBrown(splitFL);
            double splitOE = PearsonCorrelation(oddHalf, evenHalf);
            double sbOE = SpearmanBrown(splitOE);

            // Ability Grouping (Low/High) + 5 Quantiles
            double uliFrac = Math.Min(0.5, Math.Max(0.1, config.UliPct / 100.0));
            List<int> rankedDesc = Enumerable.Range(0, N)
                .OrderByDescending(i => totalScores[i]).ThenBy(i => i).ToList();
            List<int> rankedAsc = new List<int>(rankedDesc);
            rankedAsc.Reverse();

            string[] groupTag = Enumerable.Repeat("Tengah", N).ToArray();
            HashSet<int> upperSet = new HashSet<int>();
            HashSet<int> lowerSet = new HashSet<int>();
            int lowCutoff = totalMin;
            int highCutoff = totalMax;

            if (config.FormulaMode == FormulaMode.ClassicUncorrected)
            {
                double targetN = N * uliFrac;
                Dictionary<int, int> freqMap = new Dictionary<int, int>();
                foreach (int s in totalScores)
                {
                    if (!freqMap.ContainsKey(s)) freqMap[s] = 0;
                    freqMap[s]++;
                }
                List<int> uniqAsc = freqMap.Keys.OrderBy(k => k).ToList();
                int cumLow = 0;
                foreach (int s in uniqAsc)
                {
                    cumLow += freqMap[s];
                    lowCutoff = s;
                    if (cumLow >= targetN) break;
                }
                int cumHigh = 0;
                for (int u = uniqAsc.Count - 1; u >= 0; u--)
                {
                    int s = uniqAsc[u];
                    cumHigh += freqMap[s];
                    highCutoff = s;
                    if (cumHigh >= targetN) break;
                }
                if (lowCutoff >= highCutoff && uniqAsc.Count > 1)
                {
                    lowCutoff = uniqAsc[0];
                    highCutoff = uniqAsc[uniqAsc.Count - 1];
                }
                for (int i = 0; i < N; i++)
                {
                    if (totalScores[i] >= highCutoff) { upperSet.Add(i); groupTag[i] = "Atas"; }
                    else if (totalScores[i] <= lowCutoff) { lowerSet.Add(i); groupTag[i] = "Bawah"; }
                }
            }
            else
            {
                int fixedSize = Math.Max(1, Math.Min(N / 2, (int)Math.Round(N * uliFrac)));
                for (int r = 0; r < fixedSize; r++) { upperSet.Add(rankedDesc[r]); groupTag[rankedDesc[r]] = "Atas"; }
                for (int r = N - fixedSize; r < N; r++) { lowerSet.Add(rankedDesc[r]); groupTag[rankedDesc[r]] = "Bawah"; }
                highCutoff = totalScores[rankedDesc[fixedSize - 1]];
                lowCutoff = totalScores[rankedDesc[N - fixedSize]];
            }

            string[] qLabels = { "0-20%", "20-40%", "40-60%", "60-80%", "80-100%" };
            int[] quantileOfResp = new int[N];
            for (int r = 0; r < N; r++)
            {
                int qIdx = Math.Min(4, (r * 5) / N);
                quantileOfResp[rankedAsc[r]] = qIdx;
            }

            List<RespondentResult> respResults = new List<RespondentResult>();
            for (int r = 0; r < N; r++)
            {
                int idx = rankedDesc[r];
                respResults.Add(new RespondentResult {
                    Rank = r + 1,
                    Id = ds.Respondents[idx].Id,
                    Score = totalScores[idx],
                    Pct = (totalScores[idx] * 100.0) / KScored,
                    Omits = omitCountsResp[idx],
                    Group = groupTag[idx],
                    Quantile = qLabels[quantileOfResp[idx]]
                });
            }

            // Per-Item analysis
            List<ItemResult> items = new List<ItemResult>();
            for (int j = 0; j < K; j++)
            {
                bool scored = isScored[j];
                List<int> validIdx = new List<int>();
                int correctCnt = 0, omitCnt = 0, notAdminCnt = 0;
                int upCorr = 0, upVal = 0, lowCorr = 0, lowVal = 0;

                for (int i = 0; i < N; i++)
                {
                    if (rawNorm[i, j] == "__NOTADMIN__") { notAdminCnt++; continue; }
                    validIdx.Add(i);
                    int s = scores[i, j].Value;
                    correctCnt += s;
                    if (rawNorm[i, j] == "__OMIT__") omitCnt++;
                    if (upperSet.Contains(i)) { upVal++; upCorr += s; }
                    if (lowerSet.Contains(i)) { lowVal++; lowCorr += s; }
                }

                int nValid = validIdx.Count;
                double p = nValid > 0 ? (double)correctCnt / nValid : double.NaN;

                double[] itemCol = new double[nValid];
                double[] totCol = new double[nValid];
                double[] restCol = new double[nValid];
                for (int vi = 0; vi < nValid; vi++)
                {
                    int i = validIdx[vi];
                    itemCol[vi] = scores[i, j].Value;
                    totCol[vi] = totalScores[i];
                    restCol[vi] = scored ? (totalScores[i] - scores[i, j].Value) : totalScores[i];
                }

                double[] targetCol = (config.FormulaMode == FormulaMode.ClassicUncorrected) ? totCol : restCol;
                double rpbis = CalcRpbisWithMode(itemCol, targetCol, config.FormulaMode);
                double rbis = CalcBiserial(rpbis, p);
                double rit = CalcRpbisWithMode(itemCol, totCol, config.FormulaMode);
                double uli = (upVal > 0 && lowVal > 0) ? ((double)upCorr / upVal) - ((double)lowCorr / lowVal) : double.NaN;

                double alphaDrop = double.NaN;
                if (scored && KScored > 2)
                {
                    double[] restAll = new double[N];
                    for (int i = 0; i < N; i++)
                        restAll[i] = totalScores[i] - (scores[i, j].HasValue ? scores[i, j].Value : 0);
                    double restVar = (config.FormulaMode == FormulaMode.ClassicUncorrected) ? PopVariance(restAll) : SampleVariance(restAll);
                    int posInScored = scoredIndices.IndexOf(j);
                    List<double> otherVars = new List<double>();
                    for (int x = 0; x < scoredItemVars.Count; x++) if (x != posInScored) otherVars.Add(scoredItemVars[x]);
                    alphaDrop = ComputeAlpha(otherVars, restVar);
                }

                string diffCat, diffLevel;
                if (double.IsNaN(p)) { diffCat = "-"; diffLevel = "neutral"; }
                else if (p < config.VeryHard) { diffCat = "Sangat Sukar"; diffLevel = "danger"; }
                else if (p < config.Hard) { diffCat = "Sukar"; diffLevel = "warning"; }
                else if (p <= config.Easy) { diffCat = "Sedang (Ideal)"; diffLevel = "success"; }
                else if (p <= config.VeryEasy) { diffCat = "Mudah"; diffLevel = "info"; }
                else { diffCat = "Sangat Mudah"; diffLevel = "warning"; }

                string discCat, discLevel;
                if (double.IsNaN(rpbis)) { discCat = "Konstan"; discLevel = "danger"; }
                else if (rpbis < 0) { discCat = "Negatif"; discLevel = "danger"; }
                else if (rpbis < config.DiscLow) { discCat = "Rendah"; discLevel = "warning"; }
                else if (rpbis < config.DiscGood) { discCat = "Cukup"; discLevel = "info"; }
                else { discCat = "Baik"; discLevel = "success"; }

                ItemResult ir = new ItemResult();
                ir.Index = j + 1;
                ir.Name = ds.ItemNames[j];
                ir.Scored = scored;
                ir.Key = isMC ? (j < ds.Keys.Count ? ds.Keys[j].Trim().ToUpperInvariant() : "") : "-";
                ir.N = nValid;
                ir.Correct = correctCnt;
                ir.Omit = omitCnt;
                ir.NotAdmin = notAdminCnt;
                ir.P = p;
                ir.DiffCat = diffCat;
                ir.DiffLevel = diffLevel;
                ir.Rpbis = rpbis;
                ir.Rbis = rbis;
                ir.Rit = rit;
                ir.Uli = uli;
                ir.DiscCat = discCat;
                ir.DiscLevel = discLevel;
                ir.AlphaDrop = alphaDrop;

                if (isMC)
                {
                    List<string> itemRawAll = validIdx.Select(i => rawNorm[i, j]).ToList();
                    List<string> optList;
                    if (ds.OptionLists != null && j < ds.OptionLists.Count && ds.OptionLists[j] != null && ds.OptionLists[j].Count > 0)
                    {
                        optList = new List<string>(ds.OptionLists[j]);
                        foreach (string v in itemRawAll)
                            if (v != "__OMIT__" && v != "__NOTADMIN__" && !optList.Contains(v)) optList.Add(v);
                    }
                    else
                    {
                        optList = InferOptionSet(config.OptionSetPref, ir.Key, itemRawAll);
                    }

                    int[] validQCounts = new int[5];
                    foreach (int i in validIdx) validQCounts[quantileOfResp[i]]++;

                    Func<string, string, bool, OptionStat> buildOpt = (optCode, label, isSpecial) =>
                    {
                        double[] ind = new double[nValid];
                        List<double> pickedTotals = new List<double>();
                        int[] qPicked = new int[5];
                        int cnt = 0, lowP = 0, highP = 0;

                        for (int vi = 0; vi < nValid; vi++)
                        {
                            int i = validIdx[vi];
                            bool picked = (rawNorm[i, j] == optCode);
                            ind[vi] = picked ? 1.0 : 0.0;
                            if (picked)
                            {
                                cnt++;
                                pickedTotals.Add(totalScores[i]);
                                qPicked[quantileOfResp[i]]++;
                                if (lowerSet.Contains(i)) lowP++;
                                if (upperSet.Contains(i)) highP++;
                            }
                        }

                        double prop = nValid > 0 ? (double)cnt / nValid : 0;
                        double lowProp = lowVal > 0 ? (double)lowP / lowVal : 0;
                        double highProp = upVal > 0 ? (double)highP / upVal : 0;
                        double optRpbis = CalcRpbisWithMode(ind, targetCol, config.FormulaMode);
                        double optRbis = CalcBiserial(optRpbis, prop);
                        double optMean = pickedTotals.Count > 0 ? MeanOf(pickedTotals) : double.NaN;
                        double optSD = pickedTotals.Count > 1 ? Math.Sqrt(SampleVariance(pickedTotals)) : (pickedTotals.Count == 1 ? 0.0 : double.NaN);
                        double[] qProps = new double[5];
                        for (int qi = 0; qi < 5; qi++) qProps[qi] = validQCounts[qi] > 0 ? (double)qPicked[qi] / validQCounts[qi] : 0;

                        bool isKey = (!isSpecial && optCode == ir.Key);
                        string status = "Efektif", statusLevel = "success";
                        bool isBetter = false;

                        if (isKey)
                        {
                            status = "**KEY** (Kunci)";
                            statusLevel = (!double.IsNaN(optRpbis) && optRpbis >= config.DiscLow) ? "info" : "warning";
                        }
                        else if (isSpecial)
                        {
                            status = prop > 0.10 ? "Banyak Kosong" : "Omit";
                            statusLevel = prop > 0.10 ? "warning" : "neutral";
                        }
                        else
                        {
                            double keyR = double.IsNaN(rpbis) ? -999.0 : rpbis;
                            if (!double.IsNaN(optRpbis) && optRpbis > keyR && optRpbis > 0)
                            {
                                status = "Cek Kunci (R > Kunci)";
                                statusLevel = "danger";
                                ir.SuspectWrongKey = true;
                                isBetter = true;
                            }
                            else if (prop * 100.0 < config.DistMinPct)
                            {
                                status = cnt == 0 ? "Tidak Dipilih (0%)" : string.Format("Lemah (<{0}%)", config.DistMinPct);
                                statusLevel = "warning";
                                ir.IneffectiveDistCount++;
                            }
                            else if (!double.IsNaN(optRpbis) && optRpbis > 0.05)
                            {
                                status = "Menarik Kel. Atas";
                                statusLevel = "warning";
                            }
                        }

                        return new OptionStat {
                            Option = label,
                            Code = optCode,
                            IsKey = isKey,
                            IsSpecial = isSpecial,
                            IsBetterThanKey = isBetter,
                            Count = cnt,
                            Prop = prop,
                            LowProp = lowProp,
                            HighProp = highProp,
                            Rpbis = optRpbis,
                            Rbis = optRbis,
                            Mean = optMean,
                            SD = optSD,
                            QProps = qProps,
                            Status = status,
                            StatusLevel = statusLevel
                        };
                    };

                    foreach (string opt in optList) ir.Distractors.Add(buildOpt(opt, opt, false));
                    ir.Distractors.Add(buildOpt("__OMIT__", "Omit", true));
                }

                if (ir.SuspectWrongKey) ir.Flags.Add(new ItemFlag { Code = "K", Text = "Cek Kunci", Level = "danger" });
                if (double.IsNaN(rpbis)) ir.Flags.Add(new ItemFlag { Code = "LR", Text = "Varians 0", Level = "danger" });
                else if (rpbis < 0) ir.Flags.Add(new ItemFlag { Code = "LR", Text = "R Negatif", Level = "danger" });
                else if (rpbis < config.DiscLow) ir.Flags.Add(new ItemFlag { Code = "LR", Text = "R Rendah", Level = "warning" });

                if (!double.IsNaN(p) && p < config.VeryHard) ir.Flags.Add(new ItemFlag { Code = "LP", Text = "Sangat Sukar", Level = "danger" });
                else if (!double.IsNaN(p) && p > config.VeryEasy) ir.Flags.Add(new ItemFlag { Code = "HP", Text = "Sangat Mudah", Level = "warning" });

                ir.FlagCodes = string.Join(", ", ir.Flags.Select(f => f.Code).ToArray());
                ir.OverallStatus = !scored ? "pretest"
                    : (ir.Flags.Any(f => f.Level == "danger") ? "danger"
                    : (ir.Flags.Count > 0 ? "warning" : "good"));

                items.Add(ir);
            }

            List<ItemResult> scoredItems = items.Where(it => it.Scored).ToList();
            List<double> validPs = scoredItems.Select(it => it.P).Where(v => !double.IsNaN(v)).ToList();
            List<double> validRs = scoredItems.Select(it => it.Rpbis).Where(v => !double.IsNaN(v)).ToList();
            List<double> validRbis = scoredItems.Select(it => it.Rbis).Where(v => !double.IsNaN(v)).ToList();

            // Frequency distributions
            List<FreqBin> scoreFreq = new List<FreqBin>();
            for (int s = totalMin; s <= totalMax; s++)
            {
                int sc = s;
                scoreFreq.Add(new FreqBin { Label = sc.ToString(), Count = totalScores.Count(v => v == sc) });
            }

            List<FreqBin> pFreq = new List<FreqBin>();
            for (int b = 0; b < 10; b++)
            {
                double lo = b / 10.0, hi = (b + 1) / 10.0;
                int cnt = validPs.Count(v => b == 9 ? (v >= lo && v <= hi) : (v >= lo && v < hi));
                pFreq.Add(new FreqBin { Label = string.Format(CultureInfo.InvariantCulture, "{0:F1} - {1:F1}", lo, hi), Count = cnt });
            }

            double[] rBins = { -0.4,-0.3,-0.2,-0.1,0,0.1,0.2,0.3,0.4,0.5,0.6,0.7,0.8,0.9 };
            List<FreqBin> rFreq = new List<FreqBin>();
            for (int b = 0; b < rBins.Length; b++)
            {
                double lo = rBins[b], hi = Math.Round(lo + 0.1, 1);
                int cnt = validRs.Count(v => b == 0 ? (v < hi) : (b == rBins.Length - 1 ? (v >= lo) : (v >= lo && v < hi)));
                string lbl = b == 0
                    ? string.Format(CultureInfo.InvariantCulture, "< {0:F1}", hi)
                    : string.Format(CultureInfo.InvariantCulture, "{0:F1} - {1:F1}", lo, hi);
                rFreq.Add(new FreqBin { Label = lbl, Count = cnt });
            }

            return new AnalysisResult {
                Mode = ds.Mode,
                FormulaMode = config.FormulaMode,
                SourceName = ds.SourceName,
                RunTitle = runTitle ?? "",
                N = N,
                K = K,
                KScored = KScored,
                UliPct = config.UliPct,
                QLabels = qLabels,
                Summary = new TestSummary {
                    Mean = totalMean,
                    MeanPct = (totalMean / KScored) * 100.0,
                    Median = totalMedian,
                    Variance = totalVar,
                    SD = totalSD,
                    Skew = skew,
                    Kurtosis = kurtosis,
                    Min = totalMin,
                    Max = totalMax,
                    MeanP = MeanOf(validPs),
                    MeanRpbis = MeanOf(validRs),
                    MeanBiserial = MeanOf(validRbis),
                    LowCutoff = lowCutoff,
                    HighCutoff = highCutoff,
                    LowGroupN = lowerSet.Count,
                    HighGroupN = upperSet.Count,
                    Alpha = alpha,
                    SEM = sem,
                    SplitFirstLast = splitFL,
                    SBFirstLast = sbFL,
                    SplitOddEven = splitOE,
                    SBOddEven = sbOE,
                    GoodCount = scoredItems.Count(it => it.OverallStatus == "good"),
                    WarnCount = scoredItems.Count(it => it.OverallStatus == "warning"),
                    DangerCount = scoredItems.Count(it => it.OverallStatus == "danger"),
                    FlaggedCount = scoredItems.Count(it => it.Flags.Count > 0)
                },
                ScoreFreq = scoreFreq,
                PFreq = pFreq,
                RFreq = rFreq,
                Items = items,
                Respondents = respResults,
                TotalScores = totalScores,
                Config = config
            };
        }
    }
}
