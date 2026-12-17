using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OpenCTT
{
    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--self-test")
            {
                return RunSelfTest(args.Length > 1 ? args[1] : null);
            }

            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static int RunSelfTest(string odsPath)
        {
            try
            {
                // 1. Test Classic Corrected Benchmark (10 items x 40 examinees)
                ParsedDataset ds43 = FileParsers.ParseClassicHeaderText(FileParsers.GetSampleClassicText(), "SampleClassic.txt");
                AnalysisConfig cfg43 = new AnalysisConfig { FormulaMode = FormulaMode.ClassicCorrected, DiscLow = 0.0 };
                AnalysisResult r43 = PsychometricEngine.Analyze(ds43, cfg43, "Benchmark CTT Corrected");

                AssertNear("CTT Corrected Mean", r43.Summary.Mean, 5.075, 0.002);
                AssertNear("CTT Corrected SD", r43.Summary.SD, 1.385, 0.002);
                AssertNear("CTT Corrected Alpha", r43.Summary.Alpha, 0.111, 0.002);
                AssertNear("CTT Corrected SEM", r43.Summary.SEM, 1.305, 0.002);
                AssertNear("CTT Corrected Item 4 Rpbis", r43.Items[3].Rpbis, 0.264, 0.002);
                AssertNear("CTT Corrected Item 4 Rbis", r43.Items[3].Rbis, 0.334, 0.004);

                // 2. Test XLSX Export & Read-Back Round-trip
                string tmpXlsx = Path.Combine(Path.GetTempPath(), "openctt_selftest.xlsx");
                Exporters.ExportXlsx(r43, tmpXlsx);
                var readBack = FileParsers.ReadXlsxFile(tmpXlsx);
                if (readBack.Count < 10) throw new Exception("XLSX read-back failed");
                File.Delete(tmpXlsx);

                // 3. Test real ODS file if supplied
                if (!string.IsNullOrEmpty(odsPath) && File.Exists(odsPath))
                {
                    var mat = FileParsers.ReadOdsFile(odsPath);
                    if (!FileParsers.IsClassicHeaderMatrix(mat)) throw new Exception("ODS not detected as classic header matrix");
                    var dsOds = FileParsers.ParseClassicHeaderMatrix(mat, Path.GetFileName(odsPath));
                    if (dsOds.Respondents.Count != 42 || dsOds.ItemNames.Count != 44)
                        throw new Exception("Unexpected ODS dimensions");

                    // Test INPUT.txt round-trip
                    string inputTxt = Exporters.BuildClassicInputTxt(dsOds);
                    if (!FileParsers.IsClassicHeaderText(inputTxt)) throw new Exception("Generated INPUT.txt invalid");

                    // Test Classic Text report generation
                    AnalysisConfig cfg36 = new AnalysisConfig { FormulaMode = FormulaMode.ClassicUncorrected };
                    AnalysisResult r36 = PsychometricEngine.Analyze(dsOds, cfg36, "ODS Test");
                    string report = Exporters.GenerateClassicTextReport(r36, "OUTPUT_TEST.txt");
                    if (!report.Contains("Scale Statistics") || !report.Contains("Score Distribution Table"))
                        throw new Exception("Classic text report incomplete");
                }

                Console.WriteLine("SELF-TEST PASSED OK!");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SELF-TEST FAILED: " + ex.Message);
                return 1;
            }
        }

        private static void AssertNear(string label, double actual, double expected, double tol)
        {
            if (double.IsNaN(actual) || Math.Abs(actual - expected) > tol)
                throw new Exception(string.Format("{0} mismatch: actual={1:F4}, expected={2:F4}", label, actual, expected));
        }
    }
}
