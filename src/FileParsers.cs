using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace OpenCTT
{
    public static class FileParsers
    {
        public static char DetectDelimiter(string text)
        {
            string[] lines = SplitNonEmptyLines(text).Take(10).ToArray();
            if (lines.Length == 0) return ',';
            char[] candidates = new char[] { '\t', ';', ',' };
            char best = ',';
            double bestScore = -1;
            foreach (char sep in candidates)
            {
                int[] counts = lines.Select(l => SplitDelimitedLine(l, sep).Count).ToArray();
                int minC = counts.Min();
                int maxC = counts.Max();
                if (minC <= 1) continue;
                double consistency = (maxC == minC) ? 1000.0 : 100.0 / (1.0 + maxC - minC);
                double score = consistency + minC;
                if (score > bestScore) { bestScore = score; best = sep; }
            }
            return best;
        }

        public static List<string> SplitDelimitedLine(string line, char sep)
        {
            List<string> outList = new List<string>();
            StringBuilder cur = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else cur.Append(ch);
                }
                else
                {
                    if (ch == '"') inQuotes = true;
                    else if (ch == sep) { outList.Add(cur.ToString().Trim()); cur.Clear(); }
                    else cur.Append(ch);
                }
            }
            outList.Add(cur.ToString().Trim());
            return outList;
        }

        public static List<string> SplitNonEmptyLines(string text)
        {
            string clean = (text ?? "").TrimStart('\uFEFF');
            string[] raw = clean.Split(new string[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            List<string> res = new List<string>();
            foreach (string l in raw)
            {
                if (!string.IsNullOrWhiteSpace(l)) res.Add(l);
            }
            return res;
        }

        public static List<List<string>> ParseDelimitedText(string text)
        {
            char sep = DetectDelimiter(text);
            List<string> lines = SplitNonEmptyLines(text);
            List<List<string>> rows = new List<List<string>>();
            foreach (string l in lines) rows.Add(SplitDelimitedLine(l, sep));
            return NormalizeRect(rows);
        }

        private static List<List<string>> NormalizeRect(List<List<string>> rows)
        {
            int maxCol = 0;
            foreach (var r in rows) if (r.Count > maxCol) maxCol = r.Count;
            List<List<string>> result = new List<List<string>>();
            foreach (var r in rows)
            {
                List<string> copy = new List<string>(maxCol);
                for (int i = 0; i < maxCol; i++) copy.Add(i < r.Count ? (r[i] ?? "") : "");
                result.Add(copy);
            }
            return result;
        }

        public static bool IsClassicHeaderText(string text)
        {
            List<string> lines = SplitNonEmptyLines(text);
            if (lines.Count < 5) return false;
            Match m = Regex.Match(lines[0], @"^\s*(\d+)\s+(\S)\s+(\S)\s+(\d+)\s*$");
            if (!m.Success) return false;
            int k = int.Parse(m.Groups[1].Value);
            if (k < 2) return false;
            string keyLine = lines[1].Trim();
            string optLine = lines[2].Trim();
            string ynLine = lines[3].Trim();
            return keyLine.Length == k
                && optLine.Length == k && Regex.IsMatch(optLine, @"^[2-9]+$")
                && ynLine.Length == k && Regex.IsMatch(ynLine, @"^[YNyn]+$");
        }

        public static ParsedDataset ParseClassicHeaderText(string text, string sourceName)
        {
            List<string> rawLines = SplitNonEmptyLines(text);
            if (rawLines.Count < 5)
                throw new Exception("Format Teks Header Klasik tidak lengkap (minimal 4 baris header + data peserta).");

            Match m = Regex.Match(rawLines[0], @"^\s*(\d+)\s+(\S)\s+(\S)\s+(\d+)\s*$");
            if (!m.Success)
                throw new Exception("Baris 1 format header klasik tidak valid. Contoh: '10 O N 03' atau '044 O N 04'.");

            int K = int.Parse(m.Groups[1].Value);
            string omitChar = m.Groups[2].Value.ToUpperInvariant();
            string notAdminChar = m.Groups[3].Value.ToUpperInvariant();
            int idCols = int.Parse(m.Groups[4].Value);

            string keyStr = rawLines[1].Trim().ToUpperInvariant();
            string numOptStr = rawLines[2].Trim();
            string ynStr = rawLines[3].Trim().ToUpperInvariant();

            if (keyStr.Length != K)
                throw new Exception(string.Format("Baris 2 (Kunci Jawaban) panjangnya {0}, tidak cocok dengan jumlah soal ({1}).", keyStr.Length, K));
            if (numOptStr.Length != K || !Regex.IsMatch(numOptStr, @"^[2-9]+$"))
                throw new Exception(string.Format("Baris 3 (Jumlah Opsi) harus berisi {0} digit angka 2-9.", K));
            if (ynStr.Length != K || !Regex.IsMatch(ynStr, @"^[YN]+$"))
                throw new Exception(string.Format("Baris 4 (Status Y/N) harus berisi {0} huruf Y atau N.", K));

            ParsedDataset ds = new ParsedDataset();
            ds.SourceName = sourceName;
            ds.Mode = AnalysisMode.ClassicHeader;
            ds.OmitChar = omitChar;
            ds.NotAdminChar = notAdminChar;
            ds.IdCols = idCols;
            ds.IsClassicHeaderFormat = true;
            ds.NumOptionsList = new List<int>();
            ds.OptionLists = new List<List<string>>();

            bool isNumericKeys = true;
            for (int j = 0; j < K; j++)
            {
                string kChar = keyStr[j].ToString();
                if (!Regex.IsMatch(kChar, @"^[1-9]$")) isNumericKeys = false;
                ds.Keys.Add(kChar);
                ds.ItemNames.Add("Item " + (j + 1));
                ds.NumOptionsList.Add(int.Parse(numOptStr[j].ToString()));
                ds.ScoredList.Add(ynStr[j] == 'Y');
            }

            for (int j = 0; j < K; j++)
            {
                int cnt = ds.NumOptionsList[j];
                List<string> opts = new List<string>();
                for (int o = 0; o < cnt; o++)
                    opts.Add(isNumericKeys ? (o + 1).ToString() : ((char)('A' + o)).ToString());
                ds.OptionLists.Add(opts);
            }

            for (int r = 4; r < rawLines.Count; r++)
            {
                string line = rawLines[r];
                if (string.IsNullOrWhiteSpace(line)) continue;
                int safeIdLen = Math.Min(idCols, line.Length);
                string id = line.Substring(0, safeIdLen).Trim();
                string respPart = safeIdLen < line.Length ? line.Substring(safeIdLen) : "";
                if (respPart.Length > K && respPart.Trim().Length == K) respPart = respPart.Trim();

                RespondentRaw resp = new RespondentRaw();
                resp.Id = string.IsNullOrEmpty(id) ? string.Format("P{0:D2}", ds.Respondents.Count + 1) : id;
                for (int j = 0; j < K; j++)
                {
                    string ch = j < respPart.Length ? respPart[j].ToString().ToUpperInvariant() : " ";
                    if (ch == " " || ch == omitChar) resp.Responses.Add("__OMIT__");
                    else if (ch == notAdminChar) resp.Responses.Add("__NOTADMIN__");
                    else resp.Responses.Add(ch);
                }
                ds.Respondents.Add(resp);
            }

            return ds;
        }

        public static bool IsClassicHeaderMatrix(List<List<string>> matrix)
        {
            if (matrix == null || matrix.Count < 5) return false;
            List<string> r0 = matrix[0].Select(c => (c ?? "").Trim()).Where(c => c.Length > 0).ToList();
            if (r0.Count < 4) return false;
            int K;
            int idCols;
            if (!int.TryParse(r0[0], out K) || K < 2) return false;
            if (r0[1].Length != 1 || r0[2].Length != 1 || !int.TryParse(r0[3], out idCols)) return false;

            List<string> r2 = matrix[2].Select(c => (c ?? "").Trim()).Where(c => c.Length > 0).ToList();
            List<string> r3 = matrix[3].Select(c => (c ?? "").Trim().ToUpperInvariant()).Where(c => c.Length > 0).ToList();
            if (r2.Count < K || r3.Count < K) return false;

            for (int j = 0; j < K; j++)
            {
                if (!Regex.IsMatch(r2[j], @"^[2-9]$")) return false;
                if (r3[j] != "Y" && r3[j] != "N") return false;
            }
            return true;
        }

        private static List<string> ExtractRowK(List<string> row, int K, Func<string, bool> validator)
        {
            List<string> trimmed = row.Select(c => (c ?? "").Trim().ToUpperInvariant()).ToList();
            if (trimmed.Count >= K && trimmed.Take(K).All(v => v.Length > 0 && (validator == null || validator(v))))
                return trimmed.Take(K).ToList();
            if (trimmed.Count >= K + 1 && trimmed.Skip(1).Take(K).All(v => v.Length > 0 && (validator == null || validator(v))))
                return trimmed.Skip(1).Take(K).ToList();
            List<string> nonEmpty = trimmed.Where(v => v.Length > 0).ToList();
            if (nonEmpty.Count >= K) return nonEmpty.Take(K).ToList();
            throw new Exception(string.Format("Baris header klasik di spreadsheet tidak memiliki {0} kolom yang lengkap.", K));
        }

        public static ParsedDataset ParseClassicHeaderMatrix(List<List<string>> matrix, string sourceName)
        {
            List<string> r0 = matrix[0].Select(c => (c ?? "").Trim()).Where(c => c.Length > 0).ToList();
            int K = int.Parse(r0[0]);
            string omitChar = r0[1].ToUpperInvariant();
            string notAdminChar = r0[2].ToUpperInvariant();
            int idCols = int.Parse(r0[3]);

            List<string> keys = ExtractRowK(matrix[1], K, null);
            List<int> numOpts = ExtractRowK(matrix[2], K, v => Regex.IsMatch(v, @"^[2-9]$")).Select(v => int.Parse(v)).ToList();
            List<bool> scored = ExtractRowK(matrix[3], K, v => v == "Y" || v == "N").Select(v => v == "Y").ToList();

            bool isNumericKeys = keys.All(k => Regex.IsMatch(k, @"^[1-9]$"));
            ParsedDataset ds = new ParsedDataset();
            ds.SourceName = sourceName;
            ds.Mode = AnalysisMode.ClassicHeader;
            ds.Keys = keys;
            ds.NumOptionsList = numOpts;
            ds.ScoredList = scored;
            ds.OmitChar = omitChar;
            ds.NotAdminChar = notAdminChar;
            ds.IdCols = idCols;
            ds.IsClassicHeaderFormat = true;
            ds.OptionLists = new List<List<string>>();

            for (int j = 0; j < K; j++)
            {
                ds.ItemNames.Add("Item " + (j + 1));
                List<string> opts = new List<string>();
                for (int o = 0; o < numOpts[j]; o++)
                    opts.Add(isNumericKeys ? (o + 1).ToString() : ((char)('A' + o)).ToString());
                ds.OptionLists.Add(opts);
            }

            for (int r = 4; r < matrix.Count; r++)
            {
                var row = matrix[r];
                if (row == null || row.All(c => string.IsNullOrWhiteSpace(c))) continue;
                string id = (row.Count > 0 ? (row[0] ?? "").Trim() : "");
                RespondentRaw resp = new RespondentRaw();
                resp.Id = string.IsNullOrEmpty(id) ? string.Format("P{0:D2}", ds.Respondents.Count + 1) : id;
                for (int j = 0; j < K; j++)
                {
                    string ch = (j + 1 < row.Count ? (row[j + 1] ?? "").Trim().ToUpperInvariant() : "");
                    if (ch == "" || ch == omitChar) resp.Responses.Add("__OMIT__");
                    else if (ch == notAdminChar) resp.Responses.Add("__NOTADMIN__");
                    else resp.Responses.Add(ch);
                }
                ds.Respondents.Add(resp);
            }
            return ds;
        }

        public static List<string> ParseKeyString(string str, int expectedK)
        {
            string cleaned = (str ?? "").Trim().ToUpperInvariant();
            if (cleaned.Length == 0) return new List<string>();
            if (Regex.IsMatch(cleaned, @"[,;\t\s]"))
                return Regex.Split(cleaned, @"[,;\t\s]+").Where(s => s.Length > 0).ToList();
            return cleaned.Select(c => c.ToString()).ToList();
        }

        public static ParsedDataset ParseTabularMatrix(List<List<string>> matrix, AnalysisMode mode, bool hasHeader, bool hasIdCol, string manualKeyStr, string sourceName)
        {
            if (matrix == null || matrix.Count < 2)
                throw new Exception("Data terlalu sedikit. Minimal diperlukan beberapa baris peserta.");

            int startRow = hasHeader ? 1 : 0;
            int colOffset = hasIdCol ? 1 : 0;
            int totalCols = matrix[0].Count;
            int K = totalCols - colOffset;
            if (K < 2)
                throw new Exception("Jumlah kolom soal minimal 2. Cek apakah opsi 'Kolom pertama adalah ID' sudah sesuai.");

            ParsedDataset ds = new ParsedDataset();
            ds.SourceName = sourceName;
            ds.Mode = mode;

            for (int j = 0; j < K; j++)
            {
                string h = hasHeader && (j + colOffset < matrix[0].Count) ? (matrix[0][j + colOffset] ?? "").Trim() : "";
                ds.ItemNames.Add(string.IsNullOrEmpty(h) ? ("Soal " + (j + 1)) : h);
                ds.ScoredList.Add(true);
            }

            List<string> detectedKeys = new List<string>();
            for (int r = startRow; r < matrix.Count; r++)
            {
                var row = matrix[r];
                if (row == null || row.All(c => string.IsNullOrWhiteSpace(c))) continue;
                string idVal = hasIdCol ? (row[0] ?? "").Trim() : ("Peserta " + (ds.Respondents.Count + 1));
                List<string> responses = new List<string>();
                for (int j = 0; j < K; j++)
                    responses.Add((j + colOffset < row.Count ? (row[j + colOffset] ?? "").Trim() : ""));

                if (mode == AnalysisMode.MultipleChoice && ds.Respondents.Count == 0 && hasIdCol &&
                    Regex.IsMatch(idVal, @"^(KEY|KUNCI|JAWABAN|ANSWER[_\s-]?KEY)$", RegexOptions.IgnoreCase))
                {
                    detectedKeys = responses.Select(v => v.ToUpperInvariant()).ToList();
                    continue;
                }

                RespondentRaw resp = new RespondentRaw();
                resp.Id = string.IsNullOrEmpty(idVal) ? ("Peserta " + (ds.Respondents.Count + 1)) : idVal;
                resp.Responses = responses;
                ds.Respondents.Add(resp);
            }

            if (mode == AnalysisMode.MultipleChoice)
            {
                List<string> manualKeys = ParseKeyString(manualKeyStr, K);
                if (manualKeys.Count > 0)
                {
                    if (manualKeys.Count != K)
                        throw new Exception(string.Format("Jumlah kunci jawaban ({0}) tidak cocok dengan jumlah soal ({1}).", manualKeys.Count, K));
                    ds.Keys = manualKeys;
                }
                else if (detectedKeys.Count == K)
                {
                    ds.Keys = detectedKeys;
                }
                else
                {
                    throw new Exception(string.Format("Kunci jawaban belum ditemukan untuk {0} soal. Masukkan kunci di kolom Kunci Jawaban atau tambahkan baris pertama berlabel 'KUNCI'.", K));
                }
            }

            return ds;
        }

        // Pure .NET Framework 4.x ODS Reader (LibreOffice Calc)
        public static List<List<string>> ReadOdsFile(string filePath)
        {
            using (ZipArchive zip = ZipFile.OpenRead(filePath))
            {
                ZipArchiveEntry entry = zip.GetEntry("content.xml");
                if (entry == null) throw new Exception("File .ods tidak valid (content.xml tidak ditemukan).");

                XmlDocument doc = new XmlDocument();
                using (Stream s = entry.Open()) doc.Load(s);

                XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
                ns.AddNamespace("table", "urn:oasis:names:tc:opendocument:xmlns:table:1.0");
                ns.AddNamespace("text", "urn:oasis:names:tc:opendocument:xmlns:text:1.0");

                XmlNode firstTable = doc.SelectSingleNode("//table:table", ns);
                if (firstTable == null) throw new Exception("Sheet tidak ditemukan di dalam file .ods.");

                XmlNodeList rowNodes = firstTable.SelectNodes("./table:table-row", ns);
                List<List<string>> rows = new List<List<string>>();

                foreach (XmlNode rowNode in rowNodes)
                {
                    XmlNodeList cellNodes = rowNode.SelectNodes("./table:table-cell", ns);
                    List<string> rowArr = new List<string>();
                    foreach (XmlNode cell in cellNodes)
                    {
                        XmlAttribute repAttr = cell.Attributes != null ? cell.Attributes["number-columns-repeated", "urn:oasis:names:tc:opendocument:xmlns:table:1.0"] : null;
                        int rep = 1;
                        if (repAttr != null) int.TryParse(repAttr.Value, out rep);

                        XmlNodeList pNodes = cell.SelectNodes("./text:p", ns);
                        List<string> parts = new List<string>();
                        if (pNodes != null)
                        {
                            foreach (XmlNode p in pNodes) parts.Add(p.InnerText ?? "");
                        }
                        string val = string.Join(" ", parts).Trim();
                        if (rep > 200 && val.Length == 0) continue;
                        int limit = Math.Min(rep, 500);
                        for (int k = 0; k < limit; k++) rowArr.Add(val);
                    }
                    while (rowArr.Count > 0 && rowArr[rowArr.Count - 1] == "") rowArr.RemoveAt(rowArr.Count - 1);
                    if (rowArr.Any(v => v.Length > 0)) rows.Add(rowArr);
                }
                return NormalizeRect(rows);
            }
        }

        private static int ColLettersToIndex(string letters)
        {
            int col = 0;
            for (int i = 0; i < letters.Length; i++) col = col * 26 + (letters[i] - 'A' + 1);
            return col - 1;
        }

        // Pure .NET Framework 4.x XLSX Reader (Microsoft Excel OOXML)
        public static List<List<string>> ReadXlsxFile(string filePath)
        {
            using (ZipArchive zip = ZipFile.OpenRead(filePath))
            {
                List<string> sharedStrings = new List<string>();
                ZipArchiveEntry ssEntry = zip.GetEntry("xl/sharedStrings.xml");
                if (ssEntry != null)
                {
                    XmlDocument ssDoc = new XmlDocument();
                    using (Stream s = ssEntry.Open()) ssDoc.Load(s);
                    XmlNodeList siNodes = ssDoc.GetElementsByTagName("si");
                    foreach (XmlNode si in siNodes)
                    {
                        StringBuilder sb = new StringBuilder();
                        foreach (XmlNode t in ((XmlElement)si).GetElementsByTagName("t")) sb.Append(t.InnerText);
                        sharedStrings.Add(sb.ToString());
                    }
                }

                string sheetPath = "xl/worksheets/sheet1.xml";
                ZipArchiveEntry wbEntry = zip.GetEntry("xl/workbook.xml");
                ZipArchiveEntry relEntry = zip.GetEntry("xl/_rels/workbook.xml.rels");
                if (wbEntry != null && relEntry != null)
                {
                    XmlDocument wbDoc = new XmlDocument();
                    using (Stream s = wbEntry.Open()) wbDoc.Load(s);
                    XmlDocument relDoc = new XmlDocument();
                    using (Stream s = relEntry.Open()) relDoc.Load(s);

                    XmlNodeList sheets = wbDoc.GetElementsByTagName("sheet");
                    if (sheets.Count > 0)
                    {
                        XmlAttribute idAttr = sheets[0].Attributes["r:id"] ?? sheets[0].Attributes["id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships"];
                        if (idAttr != null)
                        {
                            string rId = idAttr.Value;
                            foreach (XmlNode rel in relDoc.GetElementsByTagName("Relationship"))
                            {
                                if (rel.Attributes["Id"] != null && rel.Attributes["Id"].Value == rId)
                                {
                                    string target = rel.Attributes["Target"].Value.TrimStart('/');
                                    if (!target.StartsWith("xl/", StringComparison.OrdinalIgnoreCase)) target = "xl/" + target;
                                    if (zip.GetEntry(target) != null) sheetPath = target;
                                    break;
                                }
                            }
                        }
                    }
                }

                ZipArchiveEntry sheetEntry = zip.GetEntry(sheetPath);
                if (sheetEntry == null)
                {
                    sheetEntry = zip.Entries.FirstOrDefault(e => e.FullName.StartsWith("xl/worksheets/", StringComparison.OrdinalIgnoreCase) && e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase));
                }
                if (sheetEntry == null) throw new Exception("Worksheet tidak ditemukan di dalam file .xlsx.");

                XmlDocument sheetDoc = new XmlDocument();
                using (Stream s = sheetEntry.Open()) sheetDoc.Load(s);

                XmlNodeList rowNodes = sheetDoc.GetElementsByTagName("row");
                List<List<string>> rows = new List<List<string>>();

                foreach (XmlNode rNode in rowNodes)
                {
                    XmlNodeList cNodes = ((XmlElement)rNode).GetElementsByTagName("c");
                    Dictionary<int, string> map = new Dictionary<int, string>();
                    int rowMax = -1;
                    int seq = 0;

                    foreach (XmlNode cNode in cNodes)
                    {
                        XmlElement cell = (XmlElement)cNode;
                        string rRef = cell.GetAttribute("r");
                        Match rm = Regex.Match(rRef, @"^([A-Z]+)\d+$", RegexOptions.IgnoreCase);
                        int colIdx = rm.Success ? ColLettersToIndex(rm.Groups[1].Value.ToUpperInvariant()) : seq;
                        seq++;

                        string type = cell.GetAttribute("t");
                        string val = "";
                        if (type == "s")
                        {
                            XmlNodeList vs = cell.GetElementsByTagName("v");
                            int idx;
                            if (vs.Count > 0 && int.TryParse(vs[0].InnerText, out idx) && idx >= 0 && idx < sharedStrings.Count)
                                val = sharedStrings[idx];
                        }
                        else if (type == "inlineStr")
                        {
                            StringBuilder sb = new StringBuilder();
                            foreach (XmlNode t in cell.GetElementsByTagName("t")) sb.Append(t.InnerText);
                            val = sb.ToString();
                        }
                        else
                        {
                            XmlNodeList vs = cell.GetElementsByTagName("v");
                            if (vs.Count > 0) val = vs[0].InnerText ?? "";
                        }

                        map[colIdx] = val.Trim();
                        if (colIdx > rowMax) rowMax = colIdx;
                    }

                    if (rowMax >= 0)
                    {
                        List<string> rowArr = new List<string>(rowMax + 1);
                        for (int c = 0; c <= rowMax; c++) rowArr.Add(map.ContainsKey(c) ? map[c] : "");
                        if (rowArr.Any(v => v.Length > 0)) rows.Add(rowArr);
                    }
                }
                return NormalizeRect(rows);
            }
        }

        public static string GetSampleClassicText()
        {
            return string.Join("\r\n", new string[] {
                "10 O N 03",
                "BCDCBABBAA",
                "4444444444",
                "YYYYYYYYYY",
                "01 CACCDABAAA", "02 BCDCBADCAA", "03 BABDDBABAD", "04 BADCBABCAD", "05 BAABBABABD",
                "06 BAACBABCAA", "07 BCABDABCAA", "08 BABCBABBAA", "09 BADCBACCAD", "10 BCABDABCAA",
                "11 BADBDACCAD", "12 BAACBABCAA", "13 BAABDAACAA", "14 BADCDABCAD", "15 BADCDABCAD",
                "16 BADCDACCAA", "17 BCCCDCBAAD", "18 BADCDABCAD", "19 BAAADCBAAD", "20 BADCDACCAD",
                "21 BACCDAABAD", "22 BADBDACCAD", "23 BAACDACCAD", "24 BADBBDACCD", "25 BADDBABAAD",
                "26 BABDDABCDA", "27 BADDBABAAD", "28 BCCACABDCD", "29 BADDBABAAD", "30 BADDBABAAD",
                "31 BAADDAAAAD", "32 BABBDAADAD", "33 CAACDABBAA", "34 BDABCABDBA", "35 BABBBACDDA",
                "36 BABBDABCAD", "37 BCDDDAACAA", "38 BADDDACBDD", "39 BADBDAAOAD", "40 BAACBABADD"
            });
        }

        public static List<List<string>> GenerateSamplePG()
        {
            Random rng = new Random(20261215);
            int N = 60, K = 20;
            string[] trueKeys = { "A","C","B","D","A","B","D","C","A","B","C","D","A","C","B","D","B","A","C","D" };
            string[] givenKeys = (string[])trueKeys.Clone();
            givenKeys[13] = "A"; // Deliberate wrong key on Soal 14

            double[,] profiles = {
                {-0.2, 1.5}, { 0.1, 1.4}, {-2.4, 0.8}, { 0.4, 1.6},
                { 0.0, 1.3}, { 2.1, 1.1}, {-0.3, 1.5}, { 0.2, 0.1},
                {-0.1, 1.7}, { 0.5, 1.3}, {-0.4, 1.4}, { 0.3, 1.5},
                { 0.0, 1.6}, { 0.1, 1.8}, {-0.5, 1.2}, { 0.6, 1.4},
                { 1.7, 0.9}, {-0.2, 1.5}, { 0.2, 0.2}, {-0.1, 1.4}
            };

            double[] thetas = new double[N];
            for (int i = 0; i < N; i++)
            {
                double u1 = Math.Max(1e-6, rng.NextDouble()), u2 = rng.NextDouble();
                thetas[i] = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
            }

            List<List<string>> rows = new List<List<string>>();
            List<string> header = new List<string> { "Peserta" };
            for (int j = 0; j < K; j++) header.Add(string.Format("Soal_{0:D2}", j + 1));
            rows.Add(header);

            List<string> keyRow = new List<string> { "KUNCI" };
            keyRow.AddRange(givenKeys);
            rows.Add(keyRow);

            string[] opts = { "A", "B", "C", "D" };
            for (int i = 0; i < N; i++)
            {
                List<string> row = new List<string> { string.Format("P{0:D3}", i + 1) };
                for (int j = 0; j < K; j++)
                {
                    double b = profiles[j, 0], a = profiles[j, 1];
                    string tk = trueKeys[j];
                    double prob = 1.0 / (1.0 + Math.Exp(-a * (thetas[i] - b)));
                    if (rng.NextDouble() < 0.015 && j > 15) row.Add("");
                    else if (rng.NextDouble() < prob) row.Add(tk);
                    else
                    {
                        string[] wrong = opts.Where(o => o != tk).ToArray();
                        if (j == 10) row.Add(wrong[rng.Next(2)]); // dead distractor
                        else row.Add(wrong[rng.Next(wrong.Length)]);
                    }
                }
                rows.Add(row);
            }
            return rows;
        }
    }
}
