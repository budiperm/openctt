using System;
using System.Collections.Generic;

namespace OpenCTT
{
    public enum AnalysisMode
    {
        MultipleChoice,
        ClassicHeader,
        Binary
    }

    public enum FormulaMode
    {
        ClassicUncorrected, // Uncorrected Point-Biserial (RIT), Pop Var/SD, 27% score-cutoff with ties
        ClassicCorrected,   // Corrected R-pbis * sqrt(N/(N-1)), KR-20 classic (pop item var / sample total var)
        StandardCtt         // Modern CTT (R / SPSS / jamovi): sample var & standard Pearson corrected item-total
    }

    public class RespondentRaw
    {
        public string Id { get; set; }
        public List<string> Responses { get; set; }

        public RespondentRaw()
        {
            Id = "";
            Responses = new List<string>();
        }
    }

    public class ParsedDataset
    {
        public string SourceName { get; set; }
        public AnalysisMode Mode { get; set; }
        public List<string> ItemNames { get; set; }
        public List<RespondentRaw> Respondents { get; set; }
        public List<string> Keys { get; set; }
        public List<bool> ScoredList { get; set; }
        public List<List<string>> OptionLists { get; set; }
        public List<int> NumOptionsList { get; set; }
        public string OmitChar { get; set; }
        public string NotAdminChar { get; set; }
        public int IdCols { get; set; }
        public bool IsClassicHeaderFormat { get; set; }

        public ParsedDataset()
        {
            SourceName = "";
            ItemNames = new List<string>();
            Respondents = new List<RespondentRaw>();
            Keys = new List<string>();
            ScoredList = new List<bool>();
            OmitChar = "O";
            NotAdminChar = "N";
            IdCols = 4;
        }
    }

    public class AnalysisConfig
    {
        public FormulaMode FormulaMode { get; set; }
        public string OptionSetPref { get; set; } // "auto", "ABCD", "ABCDE", "1234", "12345", "observed"
        public double VeryHard { get; set; }
        public double Hard { get; set; }
        public double Easy { get; set; }
        public double VeryEasy { get; set; }
        public double DiscLow { get; set; }
        public double DiscGood { get; set; }
        public double UliPct { get; set; }
        public double DistMinPct { get; set; }

        public AnalysisConfig()
        {
            FormulaMode = FormulaMode.ClassicUncorrected;
            OptionSetPref = "auto";
            VeryHard = 0.20;
            Hard = 0.30;
            Easy = 0.70;
            VeryEasy = 0.85;
            DiscLow = 0.20;
            DiscGood = 0.30;
            UliPct = 27.0;
            DistMinPct = 5.0;
        }
    }

    public class ItemFlag
    {
        public string Code { get; set; }  // K, LR, LP, HP
        public string Text { get; set; }
        public string Level { get; set; } // danger, warning
    }

    public class OptionStat
    {
        public string Option { get; set; }
        public string Code { get; set; }
        public bool IsKey { get; set; }
        public bool IsSpecial { get; set; }
        public bool IsBetterThanKey { get; set; }
        public int Count { get; set; }
        public double Prop { get; set; }
        public double LowProp { get; set; }
        public double HighProp { get; set; }
        public double Rpbis { get; set; }
        public double Rbis { get; set; }
        public double Mean { get; set; }
        public double SD { get; set; }
        public double[] QProps { get; set; }
        public string Status { get; set; }
        public string StatusLevel { get; set; }
    }

    public class ItemResult
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public bool Scored { get; set; }
        public string Key { get; set; }
        public int N { get; set; }
        public int Correct { get; set; }
        public int Omit { get; set; }
        public int NotAdmin { get; set; }
        public double P { get; set; }
        public string DiffCat { get; set; }
        public string DiffLevel { get; set; }
        public double Rpbis { get; set; }
        public double Rbis { get; set; }
        public double Rit { get; set; }
        public double Uli { get; set; }
        public string DiscCat { get; set; }
        public string DiscLevel { get; set; }
        public double AlphaDrop { get; set; }
        public List<OptionStat> Distractors { get; set; }
        public bool SuspectWrongKey { get; set; }
        public int IneffectiveDistCount { get; set; }
        public List<ItemFlag> Flags { get; set; }
        public string FlagCodes { get; set; }
        public string OverallStatus { get; set; } // good, warning, danger, pretest

        public ItemResult()
        {
            Distractors = new List<OptionStat>();
            Flags = new List<ItemFlag>();
            FlagCodes = "";
            OverallStatus = "good";
        }
    }

    public class RespondentResult
    {
        public int Rank { get; set; }
        public string Id { get; set; }
        public int Score { get; set; }
        public double Pct { get; set; }
        public int Omits { get; set; }
        public string Group { get; set; }
        public string Quantile { get; set; }
    }

    public class FreqBin
    {
        public string Label { get; set; }
        public int Count { get; set; }
    }

    public class TestSummary
    {
        public double Mean { get; set; }
        public double MeanPct { get; set; }
        public double Median { get; set; }
        public double Variance { get; set; }
        public double SD { get; set; }
        public double Skew { get; set; }
        public double Kurtosis { get; set; }
        public int Min { get; set; }
        public int Max { get; set; }
        public double MeanP { get; set; }
        public double MeanRpbis { get; set; }
        public double MeanBiserial { get; set; }
        public int LowCutoff { get; set; }
        public int HighCutoff { get; set; }
        public int LowGroupN { get; set; }
        public int HighGroupN { get; set; }
        public double Alpha { get; set; }
        public double SEM { get; set; }
        public double SplitFirstLast { get; set; }
        public double SBFirstLast { get; set; }
        public double SplitOddEven { get; set; }
        public double SBOddEven { get; set; }
        public int GoodCount { get; set; }
        public int WarnCount { get; set; }
        public int DangerCount { get; set; }
        public int FlaggedCount { get; set; }
    }

    public class AnalysisResult
    {
        public AnalysisMode Mode { get; set; }
        public FormulaMode FormulaMode { get; set; }
        public string SourceName { get; set; }
        public string RunTitle { get; set; }
        public int N { get; set; }
        public int K { get; set; }
        public int KScored { get; set; }
        public double UliPct { get; set; }
        public string[] QLabels { get; set; }
        public TestSummary Summary { get; set; }
        public List<FreqBin> ScoreFreq { get; set; }
        public List<FreqBin> PFreq { get; set; }
        public List<FreqBin> RFreq { get; set; }
        public List<ItemResult> Items { get; set; }
        public List<RespondentResult> Respondents { get; set; }
        public int[] TotalScores { get; set; }
        public AnalysisConfig Config { get; set; }
    }
}
