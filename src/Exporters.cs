using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace OpenCTT
{
    public static class Exporters
    {
        private static string PadL(string s, int n)
        {
            s = s ?? "";
            return s.Length >= n ? s : new string(' ', n - s.Length) + s;
        }

        private static string PadR(string s, int n)
        {
            s = s ?? "";
            return s.Length >= n ? s : s + new string(' ', n - s.Length);
        }

        public static string Fmt(double v, int dec)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "-";
            return v.ToString("F" + dec, CultureInfo.InvariantCulture);
        }

        private static string FmtCompactDec(double v, int dec)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "";
            string s = v.ToString("F" + dec, CultureInfo.InvariantCulture);
            string negZero = "-0." + new string('0', dec);
            if (s == negZero) s = "0." + new string('0', dec);
            if (s.StartsWith("0.")) return s.Substring(1);
            if (s.StartsWith("-0.")) return "-" + s.Substring(2);
            return s;
        }

        public static string GenerateClassicTextReport(AnalysisResult res, string outputFileName)
        {
            DateTime now = DateTime.Now;
            string[] months = { "Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec" };
            string dateStr = string.Format("{0:D2} {1} {2}", now.Day, months[now.Month - 1], now.Year);
            string timeStr = string.Format("{0:D2},{1:D2}", now.Hour, now.Minute);
            string inputName = string.IsNullOrEmpty(res.SourceName) ? "INPUT.txt" : res.SourceName;
            string outName = string.IsNullOrEmpty(outputFileName) ? "OUTPUT.txt" : outputFileName;
            bool isUncorrected = (res.FormulaMode == FormulaMode.ClassicUncorrected);
            bool isMC = (res.Mode == AnalysisMode.MultipleChoice || res.Mode == AnalysisMode.ClassicHeader);

            Func<int, List<string>> makeHeader = (pageNo) => new List<string> {
                string.Format("                  OpenCTT - Classical Test Theory Analysis            Page {0}", PadL(pageNo.ToString(), 2)),
                "                  Conventional Item and Test Analysis Program",
                "",
                "Item analysis for data from file " + inputName,
                string.Format("Date: {0}                                          Time: {1}", dateStr, timeStr),
                ""
            };

            List<string> pages = new List<string>();
            int page = 1;

            // PAGE 1: SUMMARY & CONFIG
            List<string> p1 = makeHeader(page++);
            p1.Add("   ********************  ANALYSIS SUMMARY INFORMATION  ********************");
            p1.Add("");
            p1.Add("         Data (Input) File: " + inputName);
            p1.Add("      Analysis Output File: " + outName);
            p1.Add("         Score Output File: NONE");
            p1.Add("           Exceptions File: NONE");
            p1.Add("    Statistics Output File: NONE");
            p1.Add("");
            p1.Add("  Scale Definition Codes:  DICHOT = Dichotomous   MPOINT = Multipoint/Survey");
            p1.Add("");
            p1.Add("  Scale:           0");
            p1.Add("               -------");
            p1.Add("Type of Scale   DICHOT");
            p1.Add("N of Items      " + PadL(res.KScored.ToString(), 6));
            p1.Add("N of Examinees  " + PadL(res.N.ToString(), 6));
            p1.Add("");
            p1.Add("                   *****  CONFIGURATION INFORMATION  *****");
            p1.Add("");
            p1.Add("             Type of Correlations:  Point-Biserial");
            p1.Add("      Correction for Spuriousness:  " + (isUncorrected ? "NO" : "YES"));
            p1.Add("                 Ability Grouping:  YES");
            p1.Add("                Subgroup Analysis:  NO");
            p1.Add("          Express Endorsements As:  PROPORTIONS");
            p1.Add("       Score Group Interval Width:   1");
            p1.Add("");
            pages.Add(string.Join("\r\n", p1));

            // PAGES 2..N: ITEM & ALTERNATIVE STATISTICS (10 items/page)
            string[] tblHead = {
                "",
                "                 Item Statistics             Alternative Statistics",
                "             -----------------------   -----------------------------------",
                "Seq.  Scale   Prop.   Disc.   Point           Prop. Endorsing   Point",
                "No.   -Item  Correct  Index   Biser.   Alt.  Total  Low   High  Biser. Key",
                "----  -----  -------  ------  ------   ----- -----  ----  ----  ------ ---",
                ""
            };

            for (int start = 0; start < res.Items.Count; start += 10)
            {
                List<string> lines = makeHeader(page++);
                lines.AddRange(tblHead);
                int end = Math.Min(res.Items.Count, start + 10);

                for (int idx = start; idx < end; idx++)
                {
                    ItemResult it = res.Items[idx];
                    string seqStr = PadL(it.Index.ToString(), 3);
                    string scaleItem = PadR("0-" + it.Index, 6);
                    string propCorr = PadL(FmtCompactDec(it.P, 2), 6);
                    string discIdx = PadL(FmtCompactDec(it.Uli, 2), 6);
                    string ptBis = PadL(FmtCompactDec(it.Rpbis, 2), 6);

                    List<string[]> altRows = new List<string[]>();
                    OptionStat bestBetter = null;

                    if (isMC && it.Distractors != null && it.Distractors.Count > 0)
                    {
                        List<OptionStat> normals = it.Distractors.Where(d => !d.IsSpecial).ToList();
                        OptionStat omitAlt = it.Distractors.FirstOrDefault(d => d.IsSpecial);
                        foreach (OptionStat d in normals)
                        {
                            if (d.IsBetterThanKey && (bestBetter == null || d.Rpbis > bestBetter.Rpbis)) bestBetter = d;
                        }
                        foreach (OptionStat d in normals)
                        {
                            altRows.Add(new string[] {
                                d.Option,
                                FmtCompactDec(d.Prop, 2),
                                FmtCompactDec(d.LowProp, 2),
                                FmtCompactDec(d.HighProp, 2),
                                FmtCompactDec(d.Rpbis, 2),
                                d.IsKey ? "*" : (d.IsBetterThanKey ? "?" : "")
                            });
                        }
                        altRows.Add(new string[] {
                            "Other",
                            FmtCompactDec(omitAlt != null ? omitAlt.Prop : 0.0, 2),
                            FmtCompactDec(omitAlt != null ? omitAlt.LowProp : 0.0, 2),
                            FmtCompactDec(omitAlt != null ? omitAlt.HighProp : 0.0, 2),
                            (omitAlt != null && omitAlt.Count > 0) ? FmtCompactDec(omitAlt.Rpbis, 2) : "",
                            ""
                        });
                    }
                    else
                    {
                        altRows.Add(new string[] { "1", FmtCompactDec(it.P, 2), "", "", FmtCompactDec(it.Rpbis, 2), "*" });
                        altRows.Add(new string[] { "0", FmtCompactDec(1.0 - it.P, 2), "", "", FmtCompactDec(-it.Rpbis, 2), "" });
                    }

                    for (int a = 0; a < altRows.Count; a++)
                    {
                        string[] ar = altRows[a];
                        string leftPart;
                        if (a == 0) leftPart = string.Format("{0}   {1} {2}  {3}  {4}", seqStr, scaleItem, propCorr, discIdx, ptBis);
                        else if (a == 1 && bestBetter != null) leftPart = PadR("           CHECK THE KEY", 35);
                        else if (a == 2 && bestBetter != null) leftPart = PadR(string.Format("   {0} was specified, {1} works better", it.Key, bestBetter.Option), 35);
                        else leftPart = new string(' ', 35);

                        string altLbl = ar[0] == "Other" ? "  Other" : PadL(ar[0], 5) + "  ";
                        string rightPart = string.Format("{0}{1} {2} {3}  {4}  {5}",
                            altLbl, PadL(ar[1], 5), PadL(ar[2], 5), PadL(ar[3], 5), PadL(ar[4], 6), PadR(ar[5], 2));
                        lines.Add(PadR(leftPart, 37) + " " + rightPart);
                    }
                    if (bestBetter != null && altRows.Count < 3)
                        lines.Add(string.Format("   {0} was specified, {1} works better", it.Key, bestBetter.Option));
                    lines.Add("");
                }
                pages.Add(string.Join("\r\n", lines));
            }

            // SCALE STATISTICS PAGE
            TestSummary s = res.Summary;
            List<string> pScale = makeHeader(page++);
            pScale.Add(string.Format("There were {0} examinees in the data file.", res.N));
            pScale.Add("");
            pScale.Add("Scale Statistics");
            pScale.Add("----------------");
            pScale.Add("");
            pScale.Add("  Scale:           0");
            pScale.Add("               -------");
            pScale.Add("N of Items      " + PadL(res.KScored.ToString(), 6));
            pScale.Add("N of Examinees  " + PadL(res.N.ToString(), 6));
            pScale.Add("Mean            " + PadL(Fmt(s.Mean, 3), 6));
            pScale.Add("Variance        " + PadL(Fmt(s.Variance, 3), 6));
            pScale.Add("Std. Dev.       " + PadL(Fmt(s.SD, 3), 6));
            pScale.Add("Skew            " + PadL(Fmt(s.Skew, 3), 6));
            pScale.Add("Kurtosis        " + PadL(Fmt(s.Kurtosis, 3), 6));
            pScale.Add("Minimum         " + PadL(Fmt(s.Min, 3), 6));
            pScale.Add("Maximum         " + PadL(Fmt(s.Max, 3), 6));
            pScale.Add("Median          " + PadL(Fmt(s.Median, 3), 6));
            pScale.Add("Alpha           " + PadL(Fmt(s.Alpha, 3), 6));
            pScale.Add("SEM             " + PadL(Fmt(s.SEM, 3), 6));
            pScale.Add("Mean P          " + PadL(Fmt(s.MeanP, 3), 6));
            pScale.Add("Mean Item-Tot.  " + PadL(Fmt(s.MeanRpbis, 3), 6));
            pScale.Add("Mean Biserial   " + PadL(Fmt(s.MeanBiserial, 3), 6));
            pScale.Add("Max Score (Low) " + PadL(s.LowCutoff.ToString(), 6));
            pScale.Add("N (Low Group)   " + PadL(s.LowGroupN.ToString(), 6));
            pScale.Add("Min Score (High)" + PadL(s.HighCutoff.ToString(), 6));
            pScale.Add("N (High Group)  " + PadL(s.HighGroupN.ToString(), 6));
            pScale.Add("");
            pages.Add(string.Join("\r\n", pScale));

            // SCORE DISTRIBUTION TABLE PAGE
            List<string> pDist = makeHeader(page++);
            pDist.Add("  SCALE # 0                Score Distribution Table");
            pDist.Add("");
            pDist.Add("  Number       Freq-      Cum");
            pDist.Add("  Correct      uency      Freq     PR    PCT");
            pDist.Add("  -------     -------    ------   ----   ----");
            pDist.Add("   . . . No examinees below this score . . .");

            int minPlot = Math.Max(0, s.Min - 1);
            int maxPlot = Math.Min(res.KScored, s.Max + 2);
            Dictionary<int, int> scoreCounts = new Dictionary<int, int>();
            foreach (int sc in res.TotalScores)
            {
                if (!scoreCounts.ContainsKey(sc)) scoreCounts[sc] = 0;
                scoreCounts[sc]++;
            }
            int cum = 0;
            for (int sc = minPlot; sc <= maxPlot; sc++)
            {
                int f = scoreCounts.ContainsKey(sc) ? scoreCounts[sc] : 0;
                cum += f;
                int pr = Math.Max(1, Math.Min(99, (int)Math.Round((cum * 100.0) / res.N)));
                int pct = (int)Math.Round((f * 100.0) / res.N);
                string bar = new string('#', Math.Min(40, pct));
                string tick = (sc % 5 == 0) ? "+" : "|";
                pDist.Add(string.Format("{0}{1}{2}{3}{4}      {5}{6}",
                    PadL(sc.ToString(), 7), PadL(f.ToString(), 13), PadL(cum.ToString(), 11),
                    PadL(pr.ToString(), 6), PadL(pct.ToString(), 7), tick, bar));
            }
            pDist.Add("   . . . No examinees above this score . . .      |");
            pDist.Add("                                                  |----+----+----+----+----+");
            pDist.Add("                                                      5    10   15   20   25");
            pDist.Add("                                                    Percentage of Examinees");
            pages.Add(string.Join("\r\n", pDist));

            return string.Join("\r\n\f\r\n", pages);
        }

        public static string BuildClassicInputTxt(ParsedDataset ds)
        {
            int K = ds.ItemNames.Count;
            string omit = string.IsNullOrEmpty(ds.OmitChar) ? "O" : ds.OmitChar;
            string notAdm = string.IsNullOrEmpty(ds.NotAdminChar) ? "N" : ds.NotAdminChar;
            int maxId = ds.Respondents.Count > 0 ? ds.Respondents.Max(r => (r.Id ?? "").Length) : 2;
            int idCols = Math.Max(Math.Max(ds.IdCols, 2), maxId);

            StringBuilder numOpts = new StringBuilder();
            StringBuilder scoredFlags = new StringBuilder();
            StringBuilder keysLine = new StringBuilder();

            for (int j = 0; j < K; j++)
            {
                int optCount = 4;
                if (ds.NumOptionsList != null && j < ds.NumOptionsList.Count) optCount = ds.NumOptionsList[j];
                else if (ds.OptionLists != null && j < ds.OptionLists.Count && ds.OptionLists[j] != null) optCount = ds.OptionLists[j].Count;
                numOpts.Append(Math.Max(2, Math.Min(9, optCount)));

                bool sc = (ds.ScoredList == null || j >= ds.ScoredList.Count || ds.ScoredList[j]);
                scoredFlags.Append(sc ? "Y" : "N");

                string k = (j < ds.Keys.Count && !string.IsNullOrEmpty(ds.Keys[j])) ? ds.Keys[j].Substring(0, 1).ToUpperInvariant() : "A";
                keysLine.Append(k);
            }

            List<string> lines = new List<string> {
                string.Format("{0:D3} {1} {2} {3:D2}", K, omit, notAdm, idCols),
                keysLine.ToString(),
                numOpts.ToString(),
                scoredFlags.ToString()
            };

            foreach (RespondentRaw r in ds.Respondents)
            {
                string idStr = PadR((r.Id ?? "").Length > idCols ? r.Id.Substring(0, idCols) : (r.Id ?? ""), idCols);
                StringBuilder ans = new StringBuilder();
                for (int j = 0; j < K; j++)
                {
                    string v = j < r.Responses.Count ? (r.Responses[j] ?? "") : "";
                    if (v == "__OMIT__" || v == "") ans.Append(omit);
                    else if (v == "__NOTADMIN__") ans.Append(notAdm);
                    else ans.Append(v.Trim().ToUpperInvariant().Substring(0, 1));
                }
                lines.Add(idStr + ans.ToString());
            }
            return string.Join("\r\n", lines);
        }

        // ---------------- NATIVE OOXML .XLSX WRITER ----------------

        private static string XmlEsc(object v)
        {
            string s = v == null ? "" : Convert.ToString(v, CultureInfo.InvariantCulture);
            s = Regex.Replace(s, @"[\x00-\x08\x0B\x0C\x0E-\x1F]", "");
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        private static string ColIndexToLetters(int idx)
        {
            string s = "";
            int n = idx + 1;
            while (n > 0)
            {
                int rem = (n - 1) % 26;
                s = ((char)('A' + rem)) + s;
                n = (n - 1) / 26;
            }
            return s;
        }

        private class SheetSpec
        {
            public string Name;
            public string[] Headers;
            public List<object[]> Rows;
        }

        private static string BuildWorksheetXml(SheetSpec sheet)
        {
            int numCols = sheet.Headers.Length;
            int[] widths = new int[numCols];
            for (int c = 0; c < numCols; c++) widths[c] = Math.Max(8, sheet.Headers[c].Length + 4);
            foreach (object[] r in sheet.Rows)
            {
                for (int c = 0; c < numCols && c < r.Length; c++)
                {
                    int len = (r[c] == null ? "" : Convert.ToString(r[c], CultureInfo.InvariantCulture)).Length + 3;
                    if (len > widths[c]) widths[c] = Math.Min(44, len);
                }
            }

            StringBuilder sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
            sb.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>");
            sb.Append("<cols>");
            for (int c = 0; c < numCols; c++)
                sb.AppendFormat("<col min=\"{0}\" max=\"{0}\" width=\"{1}\" customWidth=\"1\"/>", c + 1, widths[c]);
            sb.Append("</cols><sheetData>");

            // Header row
            sb.Append("<row r=\"1\" ht=\"22\" customHeight=\"1\">");
            for (int c = 0; c < numCols; c++)
                sb.AppendFormat("<c r=\"{0}1\" s=\"1\" t=\"inlineStr\"><is><t>{1}</t></is></c>", ColIndexToLetters(c), XmlEsc(sheet.Headers[c]));
            sb.Append("</row>");

            for (int r = 0; r < sheet.Rows.Count; r++)
            {
                int rowNum = r + 2;
                object[] row = sheet.Rows[r];
                sb.AppendFormat("<row r=\"{0}\">", rowNum);
                for (int c = 0; c < row.Length; c++)
                {
                    object val = row[c];
                    string cellRef = ColIndexToLetters(c) + rowNum;
                    if (val is int || val is long)
                    {
                        sb.AppendFormat("<c r=\"{0}\"><v>{1}</v></c>", cellRef, Convert.ToString(val, CultureInfo.InvariantCulture));
                    }
                    else if (val is double)
                    {
                        double dv = (double)val;
                        if (!double.IsNaN(dv) && !double.IsInfinity(dv))
                            sb.AppendFormat("<c r=\"{0}\"><v>{1}</v></c>", cellRef, dv.ToString(CultureInfo.InvariantCulture));
                        else
                            sb.AppendFormat("<c r=\"{0}\" t=\"inlineStr\"><is><t>-</t></is></c>", cellRef);
                    }
                    else
                    {
                        sb.AppendFormat("<c r=\"{0}\" t=\"inlineStr\"><is><t>{1}</t></is></c>", cellRef, XmlEsc(val));
                    }
                }
                sb.Append("</row>");
            }

            sb.Append("</sheetData></worksheet>");
            return sb.ToString();
        }

        private static void WriteEntry(ZipArchive zip, string path, string content)
        {
            ZipArchiveEntry e = zip.CreateEntry(path, CompressionLevel.Optimal);
            using (StreamWriter sw = new StreamWriter(e.Open(), new UTF8Encoding(false))) sw.Write(content);
        }

        private static void WriteXlsxWorkbook(string filePath, List<SheetSpec> sheets)
        {
            List<string> safeNames = new List<string>();
            for (int i = 0; i < sheets.Count; i++)
            {
                string sn = Regex.Replace(sheets[i].Name ?? ("Sheet" + (i + 1)), @"[:\\/?*\[\]]", "");
                if (sn.Length > 31) sn = sn.Substring(0, 31);
                if (sn.Length == 0) sn = "Sheet" + (i + 1);
                safeNames.Add(sn);
            }

            StringBuilder ct = new StringBuilder();
            ct.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            ct.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
            ct.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
            ct.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
            ct.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
            ct.Append("<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
            for (int i = 0; i < sheets.Count; i++)
                ct.AppendFormat("<Override PartName=\"/xl/worksheets/sheet{0}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>", i + 1);
            ct.Append("</Types>");

            string rootRels = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
                + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                + "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>"
                + "</Relationships>";

            StringBuilder wb = new StringBuilder();
            wb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            wb.Append("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");
            for (int i = 0; i < sheets.Count; i++)
                wb.AppendFormat("<sheet name=\"{0}\" sheetId=\"{1}\" r:id=\"rId{1}\"/>", XmlEsc(safeNames[i]), i + 1);
            wb.Append("</sheets></workbook>");

            StringBuilder wbRels = new StringBuilder();
            wbRels.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            wbRels.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
            for (int i = 0; i < sheets.Count; i++)
                wbRels.AppendFormat("<Relationship Id=\"rId{0}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{0}.xml\"/>", i + 1);
            wbRels.AppendFormat("<Relationship Id=\"rId{0}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>", sheets.Count + 1);
            wbRels.Append("</Relationships>");

            string styles = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
                + "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">"
                + "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font></fonts>"
                + "<fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill><fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF1E3A8A\"/><bgColor indexed=\"64\"/></patternFill></fill></fills>"
                + "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>"
                + "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>"
                + "<cellXfs count=\"2\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/><xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyAlignment=\"1\"><alignment vertical=\"center\"/></xf></cellXfs>"
                + "</styleSheet>";

            if (File.Exists(filePath)) File.Delete(filePath);
            using (ZipArchive zip = ZipFile.Open(filePath, ZipArchiveMode.Create))
            {
                WriteEntry(zip, "[Content_Types].xml", ct.ToString());
                WriteEntry(zip, "_rels/.rels", rootRels);
                WriteEntry(zip, "xl/workbook.xml", wb.ToString());
                WriteEntry(zip, "xl/_rels/workbook.xml.rels", wbRels.ToString());
                WriteEntry(zip, "xl/styles.xml", styles);
                for (int i = 0; i < sheets.Count; i++)
                    WriteEntry(zip, string.Format("xl/worksheets/sheet{0}.xml", i + 1), BuildWorksheetXml(sheets[i]));
            }
        }

        private static object RoundOrDash(double v, int dec)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "-";
            return Math.Round(v, dec);
        }

        public static void ExportXlsx(AnalysisResult res, string filePath)
        {
            bool isMC = (res.Mode == AnalysisMode.MultipleChoice || res.Mode == AnalysisMode.ClassicHeader);
            TestSummary s = res.Summary;

            List<object[]> sumRows = new List<object[]> {
                new object[] { "Judul Analisis (Run Title)", string.IsNullOrEmpty(res.RunTitle) ? "Analisis Butir Soal" : res.RunTitle },
                new object[] { "Sumber File", res.SourceName },
                new object[] { "Mode Rumus", res.FormulaMode == FormulaMode.ClassicUncorrected ? "Klasik CTT (Uncorrected)" : (res.FormulaMode == FormulaMode.ClassicCorrected ? "Klasik CTT (Corrected + KR-20)" : "Standar CTT Modern (R/SPSS)") },
                new object[] { "Jumlah Peserta (N)", res.N },
                new object[] { "Total Soal (K)", res.K },
                new object[] { "Soal Diskor (Y)", res.KScored },
                new object[] { "Mean", RoundOrDash(s.Mean, 3) },
                new object[] { "Mean (%)", RoundOrDash(s.MeanPct, 2) },
                new object[] { "Median", RoundOrDash(s.Median, 2) },
                new object[] { "Variance", RoundOrDash(s.Variance, 3) },
                new object[] { "Std. Dev. (SD)", RoundOrDash(s.SD, 3) },
                new object[] { "Skew", RoundOrDash(s.Skew, 3) },
                new object[] { "Kurtosis", RoundOrDash(s.Kurtosis, 3) },
                new object[] { "Minimum", s.Min },
                new object[] { "Maximum", s.Max },
                new object[] { "Mean P", RoundOrDash(s.MeanP, 3) },
                new object[] { "Mean Item-Tot. (R-pbis)", RoundOrDash(s.MeanRpbis, 3) },
                new object[] { "Mean Biserial (R-bis)", RoundOrDash(s.MeanBiserial, 3) },
                new object[] { "Alpha (KR-20)", RoundOrDash(s.Alpha, 3) },
                new object[] { "SEM", RoundOrDash(s.SEM, 3) },
                new object[] { "Max Score (Low Group)", s.LowCutoff },
                new object[] { "N (Low Group)", s.LowGroupN },
                new object[] { "Min Score (High Group)", s.HighCutoff },
                new object[] { "N (High Group)", s.HighGroupN },
                new object[] { "Split-Half (First-Last)", RoundOrDash(s.SplitFirstLast, 3) },
                new object[] { "Spearman-Brown (First-Last)", RoundOrDash(s.SBFirstLast, 3) },
                new object[] { "Split-Half (Odd-Even)", RoundOrDash(s.SplitOddEven, 3) },
                new object[] { "Spearman-Brown (Odd-Even)", RoundOrDash(s.SBOddEven, 3) }
            };

            List<object[]> itemRows = new List<object[]>();
            foreach (ItemResult it in res.Items)
            {
                itemRows.Add(new object[] {
                    it.Index, it.Name, it.Scored ? "Yes" : "No", it.Key, it.N, it.Correct, it.Omit, it.NotAdmin,
                    RoundOrDash(it.P, 3), it.DiffCat, RoundOrDash(it.Rpbis, 3), RoundOrDash(it.Rbis, 3),
                    RoundOrDash(it.Uli, 3), RoundOrDash(it.AlphaDrop, 3),
                    string.IsNullOrEmpty(it.FlagCodes) ? "-" : it.FlagCodes,
                    it.Flags.Count > 0 ? string.Join("; ", it.Flags.Select(f => f.Code + ": " + f.Text).ToArray()) : "Baik"
                });
            }

            List<SheetSpec> sheets = new List<SheetSpec> {
                new SheetSpec { Name = "Ringkasan Tes", Headers = new string[] { "Metrik", "Nilai" }, Rows = sumRows },
                new SheetSpec {
                    Name = "Analisis Butir Soal",
                    Headers = new string[] { "No", "Nama Soal", "Scored", "Kunci", "N", "Benar", "Omit", "Not Admin", "P", "Kategori P", "R-pbis", "R-bis", "Disc. Index (ULI)", "Alpha w/o", "Flag", "Keterangan" },
                    Rows = itemRows
                }
            };

            if (isMC)
            {
                List<object[]> distRows = new List<object[]>();
                foreach (ItemResult it in res.Items)
                {
                    foreach (OptionStat d in it.Distractors)
                    {
                        distRows.Add(new object[] {
                            it.Index, it.Name, d.Option, d.IsKey ? "**KEY**" : "", d.Count,
                            RoundOrDash(d.Prop, 3), RoundOrDash(d.LowProp, 3), RoundOrDash(d.HighProp, 3),
                            RoundOrDash(d.Rpbis, 3), RoundOrDash(d.Rbis, 3),
                            RoundOrDash(d.Mean, 3), RoundOrDash(d.SD, 3),
                            RoundOrDash(d.QProps[0], 3), RoundOrDash(d.QProps[1], 3), RoundOrDash(d.QProps[2], 3),
                            RoundOrDash(d.QProps[3], 3), RoundOrDash(d.QProps[4], 3), d.Status
                        });
                    }
                }
                sheets.Add(new SheetSpec {
                    Name = "Option Statistics",
                    Headers = new string[] { "No", "Soal", "Opsi", "Kunci", "N", "Prop.", "Low", "High", "R-pbis", "R-bis", "Mean", "SD", "0-20%", "20-40%", "40-60%", "60-80%", "80-100%", "Evaluasi" },
                    Rows = distRows
                });
            }

            int maxFreq = Math.Max(res.ScoreFreq.Count, Math.Max(res.PFreq.Count, res.RFreq.Count));
            List<object[]> freqRows = new List<object[]>();
            for (int i = 0; i < maxFreq; i++)
            {
                FreqBin sf = i < res.ScoreFreq.Count ? res.ScoreFreq[i] : null;
                FreqBin pf = i < res.PFreq.Count ? res.PFreq[i] : null;
                FreqBin rf = i < res.RFreq.Count ? res.RFreq[i] : null;
                freqRows.Add(new object[] {
                    sf != null ? sf.Label : "", sf != null ? (object)sf.Count : "", "",
                    pf != null ? pf.Label : "", pf != null ? (object)pf.Count : "", "",
                    rf != null ? rf.Label : "", rf != null ? (object)rf.Count : ""
                });
            }
            sheets.Add(new SheetSpec {
                Name = "Distribusi Frekuensi",
                Headers = new string[] { "Skor Total", "Frek. Skor", "", "Rentang P", "Frek. P", "", "Rentang R-pbis", "Frek. R-pbis" },
                Rows = freqRows
            });

            List<object[]> respRows = new List<object[]>();
            foreach (RespondentResult r in res.Respondents)
                respRows.Add(new object[] { r.Rank, r.Id, r.Score, RoundOrDash(r.Pct, 2), r.Omits, r.Group, r.Quantile });
            sheets.Add(new SheetSpec {
                Name = "Skor Peserta",
                Headers = new string[] { "Peringkat", "ID / Nama Peserta", "Skor Benar", "Nilai (0-100)", "Omit", "Kelompok", "Kuantil" },
                Rows = respRows
            });

            WriteXlsxWorkbook(filePath, sheets);
        }

        public static void ExportCsvItems(AnalysisResult res, string filePath)
        {
            List<string> lines = new List<string> {
                "No,Nama_Soal,Scored,Kunci,N,Benar,Omit,P,Kategori_P,Rpbis,Rbis,ULI,Alpha_wo,Flag"
            };
            foreach (ItemResult it in res.Items)
            {
                lines.Add(string.Format(CultureInfo.InvariantCulture,
                    "{0},\"{1}\",{2},{3},{4},{5},{6},{7},\"{8}\",{9},{10},{11},{12},\"{13}\"",
                    it.Index, it.Name.Replace("\"", "\"\""), it.Scored ? "Yes" : "No", it.Key,
                    it.N, it.Correct, it.Omit, Fmt(it.P, 3), it.DiffCat,
                    Fmt(it.Rpbis, 3), Fmt(it.Rbis, 3), Fmt(it.Uli, 3), Fmt(it.AlphaDrop, 3), it.FlagCodes));
            }
            File.WriteAllText(filePath, string.Join("\r\n", lines), new UTF8Encoding(true));
        }

        public static void ExportTemplateXlsx(bool binaryMode, string filePath)
        {
            SheetSpec spec = new SheetSpec();
            spec.Headers = new string[] { "Peserta", "Soal_01", "Soal_02", "Soal_03", "Soal_04", "Soal_05" };
            if (binaryMode)
            {
                spec.Name = "Data Skor Biner";
                spec.Rows = new List<object[]> {
                    new object[] { "Peserta_01", 1, 1, 1, 1, 1 },
                    new object[] { "Peserta_02", 1, 0, 1, 1, 0 },
                    new object[] { "Peserta_03", 0, 1, 0, 0, 1 },
                    new object[] { "Peserta_04", 1, 1, 1, 1, 1 }
                };
            }
            else
            {
                spec.Name = "Data Pilihan Ganda";
                spec.Rows = new List<object[]> {
                    new object[] { "KUNCI", "A", "C", "B", "D", "A" },
                    new object[] { "Peserta_01", "A", "C", "B", "D", "A" },
                    new object[] { "Peserta_02", "A", "B", "B", "D", "C" },
                    new object[] { "Peserta_03", "D", "C", "A", "B", "A" },
                    new object[] { "Peserta_04", "A", "C", "B", "D", "A" }
                };
            }
            WriteXlsxWorkbook(filePath, new List<SheetSpec> { spec });
        }
    }
}
