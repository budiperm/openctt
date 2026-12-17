using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace OpenCTT
{
    public class DDPlotControl : Control
    {
        private AnalysisResult _result;
        private List<PointF> _points = new List<PointF>();
        private ToolTip _tip = new ToolTip();
        private int _hoveredIdx = -1;

        public event Action<int> ItemClicked;

        public DDPlotControl()
        {
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 8.5f);
        }

        public void SetData(AnalysisResult result)
        {
            _result = result;
            _hoveredIdx = -1;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            using (Pen borderPen = new Pen(Color.FromArgb(226, 232, 240)))
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

            if (_result == null || _result.Items.Count == 0)
            {
                TextRenderer.DrawText(g, "Jalankan analisis untuk menampilkan Peta Kesukaran vs Daya Pembeda.", Font, ClientRectangle, Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            int padL = 56, padR = 24, padT = 34, padB = 46;
            int plotW = Math.Max(60, Width - padL - padR);
            int plotH = Math.Max(60, Height - padT - padB);

            using (Font titleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                g.DrawString("Peta Tingkat Kesukaran (P) vs Daya Pembeda (R-pbis)", titleFont, Brushes.Black, padL, 10);

            List<double> validR = _result.Items.Where(i => !double.IsNaN(i.Rpbis)).Select(i => i.Rpbis).ToList();
            double minY = Math.Min(-0.3, Math.Floor(((validR.Count > 0 ? Math.Min(0, validR.Min()) : 0) - 0.1) * 10.0) / 10.0);
            double maxY = Math.Max(0.8, Math.Ceiling(((validR.Count > 0 ? Math.Max(0.6, validR.Max()) : 0.6) + 0.1) * 10.0) / 10.0);

            Func<double, float> sx = p => (float)(padL + p * plotW);
            Func<double, float> sy = r => (float)(padT + ((maxY - r) / (maxY - minY)) * plotH);

            // Plot background
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(248, 250, 252)))
                g.FillRectangle(bg, padL, padT, plotW, plotH);

            // Ideal zone rectangle
            float ix = sx(_result.Config.Hard);
            float iw = sx(_result.Config.Easy) - ix;
            float iy = sy(maxY);
            float ih = Math.Max(0, sy(_result.Config.DiscLow) - iy);
            using (SolidBrush idealBrush = new SolidBrush(Color.FromArgb(165, 220, 252, 231)))
                g.FillRectangle(idealBrush, ix, iy, iw, ih);
            using (Font fSmall = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (SolidBrush bGreen = new SolidBrush(Color.FromArgb(21, 128, 61)))
                g.DrawString("ZONA IDEAL", fSmall, bGreen, ix + Math.Max(4, iw / 2 - 34), iy + 5);

            // Grid X
            using (Pen gridPen = new Pen(Color.FromArgb(226, 232, 240)))
            using (Brush axisBrush = new SolidBrush(Color.FromArgb(71, 85, 105)))
            {
                for (int t = 0; t <= 10; t++)
                {
                    double p = t / 10.0;
                    float x = sx(p);
                    g.DrawLine(gridPen, x, padT, x, padT + plotH);
                    if (t % 2 == 0)
                        g.DrawString(p.ToString("0.0", CultureInfo.InvariantCulture), Font, axisBrush, x - 10, padT + plotH + 4);
                }

                // Grid Y
                for (double r = Math.Ceiling(minY / 0.2) * 0.2; r <= maxY + 0.001; r += 0.2)
                {
                    float y = sy(r);
                    bool isZero = Math.Abs(r) < 0.001;
                    using (Pen py = new Pen(isZero ? Color.FromArgb(148, 163, 184) : Color.FromArgb(226, 232, 240), isZero ? 1.4f : 1f))
                        g.DrawLine(py, padL, y, padL + plotW, y);
                    g.DrawString(r.ToString("0.0", CultureInfo.InvariantCulture), Font, axisBrush, 8, y - 7);
                }

                // Threshold line
                using (Pen dashPen = new Pen(Color.FromArgb(217, 119, 6), 1.3f))
                {
                    dashPen.DashStyle = DashStyle.Dash;
                    float ty = sy(_result.Config.DiscLow);
                    g.DrawLine(dashPen, padL, ty, padL + plotW, ty);
                }

                g.DrawRectangle(new Pen(Color.FromArgb(203, 213, 225)), padL, padT, plotW, plotH);
                g.DrawString("Tingkat Kesukaran (P-value: 0 = Sukar, 1 = Mudah)", Font, axisBrush, padL + plotW / 2 - 125, Height - 20);
            }

            // Points
            _points.Clear();
            using (Font ptFont = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            {
                for (int i = 0; i < _result.Items.Count; i++)
                {
                    ItemResult it = _result.Items[i];
                    double rVal = double.IsNaN(it.Rpbis) ? 0 : Math.Max(minY, Math.Min(maxY, it.Rpbis));
                    float cx = sx(double.IsNaN(it.P) ? 0 : it.P);
                    float cy = sy(rVal);
                    _points.Add(new PointF(cx, cy));

                    Color c = it.OverallStatus == "danger" ? Color.FromArgb(220, 38, 38)
                        : (it.OverallStatus == "warning" ? Color.FromArgb(217, 119, 6)
                        : (it.Scored ? Color.FromArgb(22, 163, 74) : Color.Gray));
                    float rad = (i == _hoveredIdx) ? 7.5f : 5.5f;
                    using (SolidBrush br = new SolidBrush(c))
                        g.FillEllipse(br, cx - rad, cy - rad, rad * 2, rad * 2);
                    g.DrawEllipse(Pens.White, cx - rad, cy - rad, rad * 2, rad * 2);
                    g.DrawString(it.Index.ToString(), ptFont, Brushes.DimGray, cx - 5, cy - rad - 12);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_result == null || _points.Count == 0) return;
            int found = -1;
            double bestDist = 11.0;
            for (int i = 0; i < _points.Count; i++)
            {
                double dx = e.X - _points[i].X, dy = e.Y - _points[i].Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d < bestDist) { bestDist = d; found = i; }
            }
            if (found != _hoveredIdx)
            {
                _hoveredIdx = found;
                Invalidate();
                if (found >= 0)
                {
                    ItemResult it = _result.Items[found];
                    string txt = string.Format("{0} (No. {1})\nP = {2} ({3})\nR-pbis = {4} | R-bis = {5}\nFlag: {6}",
                        it.Name, it.Index, Exporters.Fmt(it.P, 3), it.DiffCat,
                        Exporters.Fmt(it.Rpbis, 3), Exporters.Fmt(it.Rbis, 3),
                        string.IsNullOrEmpty(it.FlagCodes) ? "Baik" : it.FlagCodes);
                    _tip.Show(txt, this, e.X + 14, e.Y + 14, 4000);
                    this.Cursor = Cursors.Hand;
                }
                else
                {
                    _tip.Hide(this);
                    this.Cursor = Cursors.Default;
                }
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_hoveredIdx >= 0 && ItemClicked != null) ItemClicked(_hoveredIdx);
        }
    }

    public class HistogramControl : Control
    {
        private AnalysisResult _result;

        public HistogramControl()
        {
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 8.5f);
        }

        public void SetData(AnalysisResult result)
        {
            _result = result;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            using (Pen borderPen = new Pen(Color.FromArgb(226, 232, 240)))
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

            if (_result == null || _result.TotalScores == null || _result.TotalScores.Length == 0) return;

            int padL = 46, padR = 20, padT = 34, padB = 46;
            int plotW = Math.Max(60, Width - padL - padR);
            int plotH = Math.Max(60, Height - padT - padB);

            using (Font titleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                g.DrawString("Distribusi Skor Total Peserta", titleFont, Brushes.Black, padL, 10);

            int minS = _result.Summary.Min, maxS = _result.Summary.Max;
            int range = Math.Max(1, maxS - minS);
            List<int> bStart = new List<int>(), bEnd = new List<int>(), bCnt = new List<int>();
            List<string> bLbl = new List<string>();

            if (range <= 12)
            {
                for (int s = minS; s <= maxS; s++)
                {
                    int sc = s;
                    bStart.Add(sc); bEnd.Add(sc); bLbl.Add(sc.ToString());
                    bCnt.Add(_result.TotalScores.Count(v => v == sc));
                }
            }
            else
            {
                int binCount = Math.Min(12, Math.Max(6, (int)Math.Ceiling(Math.Sqrt(_result.N))));
                int bw = Math.Max(1, (int)Math.Ceiling((range + 1.0) / binCount));
                for (int s = minS; s <= maxS; s += bw)
                {
                    int end = Math.Min(maxS, s + bw - 1);
                    int lo = s, hi = end;
                    bStart.Add(lo); bEnd.Add(hi);
                    bLbl.Add(lo == hi ? lo.ToString() : lo + "-" + hi);
                    bCnt.Add(_result.TotalScores.Count(v => v >= lo && v <= hi));
                }
            }

            int maxCnt = Math.Max(1, bCnt.Max());
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(248, 250, 252)))
                g.FillRectangle(bg, padL, padT, plotW, plotH);

            using (Pen gridPen = new Pen(Color.FromArgb(226, 232, 240)))
            using (Brush axisBrush = new SolidBrush(Color.FromArgb(71, 85, 105)))
            {
                for (int i = 0; i <= 5; i++)
                {
                    int v = (int)Math.Round((maxCnt / 5.0) * i);
                    float y = padT + plotH - (float)((v * 1.0 / maxCnt) * plotH);
                    g.DrawLine(gridPen, padL, y, padL + plotW, y);
                    g.DrawString(v.ToString(), Font, axisBrush, 10, y - 7);
                }

                float slot = (float)plotW / bCnt.Count;
                using (SolidBrush barBrush = new SolidBrush(Color.FromArgb(59, 130, 246)))
                {
                    for (int i = 0; i < bCnt.Count; i++)
                    {
                        float bh = (float)((bCnt[i] * 1.0 / maxCnt) * plotH);
                        float x = padL + i * slot + 3;
                        float w = Math.Max(4, slot - 6);
                        float y = padT + plotH - bh;
                        g.FillRectangle(barBrush, x, y, w, bh);
                        if (bCnt[i] > 0) g.DrawString(bCnt[i].ToString(), Font, Brushes.Black, x + w / 2 - 5, y - 15);
                        g.DrawString(bLbl[i], Font, axisBrush, x + w / 2 - 8, padT + plotH + 4);
                    }
                }

                // Mean line
                double minVal = bStart[0], maxVal = bEnd[bEnd.Count - 1] + 1;
                float mx = (float)(padL + ((_result.Summary.Mean - minVal + 0.5) / Math.Max(1.0, maxVal - minVal)) * plotW);
                mx = Math.Max(padL + 2, Math.Min(padL + plotW - 2, mx));
                using (Pen meanPen = new Pen(Color.FromArgb(220, 38, 38), 2f))
                {
                    meanPen.DashStyle = DashStyle.Dash;
                    g.DrawLine(meanPen, mx, padT, mx, padT + plotH);
                }
                using (Font mf = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (SolidBrush mb = new SolidBrush(Color.FromArgb(220, 38, 38)))
                    g.DrawString("Mean: " + Exporters.Fmt(_result.Summary.Mean, 2), mf, mb, Math.Min(padL + plotW - 80, mx + 4), padT + 4);

                g.DrawRectangle(new Pen(Color.FromArgb(203, 213, 225)), padL, padT, plotW, plotH);
                g.DrawString("Rentang Skor Benar (maks " + _result.KScored + ")", Font, axisBrush, padL + plotW / 2 - 75, Height - 20);
            }
        }
    }

    public class QuantilePlotControl : Control
    {
        private ItemResult _item;
        private string[] _qLabels = { "0-20%", "20-40%", "40-60%", "60-80%", "80-100%" };
        private static readonly Color[] OptColors = {
            Color.FromArgb(153, 27, 27),
            Color.FromArgb(21, 128, 61),
            Color.FromArgb(29, 78, 216),
            Color.FromArgb(133, 77, 14),
            Color.FromArgb(126, 34, 206),
            Color.FromArgb(15, 118, 110)
        };

        public QuantilePlotControl()
        {
            this.DoubleBuffered = true;
            this.ResizeRedraw = true;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 8.5f);
        }

        public void SetItem(ItemResult item, string[] qLabels)
        {
            _item = item;
            if (qLabels != null && qLabels.Length == 5) _qLabels = qLabels;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            using (Pen borderPen = new Pen(Color.FromArgb(226, 232, 240)))
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

            if (_item == null || _item.Distractors == null || _item.Distractors.Count == 0)
            {
                TextRenderer.DrawText(g, "Pilih soal pada mode Pilihan Ganda / Header Klasik untuk melihat Quantile Plot.", Font, ClientRectangle, Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            List<OptionStat> opts = _item.Distractors.Where(d => !d.IsSpecial).ToList();
            int padL = 46, padR = 86, padT = 32, padB = 40;
            int plotW = Math.Max(60, Width - padL - padR);
            int plotH = Math.Max(60, Height - padT - padB);

            using (Font tf = new Font("Segoe UI", 9f, FontStyle.Bold))
                g.DrawString(string.Format("Quantile Plot - {0} (Garis tebal * = Kunci {1})", _item.Name, _item.Key), tf, Brushes.Black, padL, 8);

            using (SolidBrush bg = new SolidBrush(Color.FromArgb(248, 250, 252)))
                g.FillRectangle(bg, padL, padT, plotW, plotH);

            float[] xs = new float[5];
            for (int i = 0; i < 5; i++) xs[i] = padL + (i / 4.0f) * plotW;
            Func<double, float> sy = p => (float)(padT + plotH - p * plotH);

            using (Pen gp = new Pen(Color.FromArgb(226, 232, 240)))
            using (Brush ab = new SolidBrush(Color.FromArgb(71, 85, 105)))
            {
                for (int p = 0; p <= 10; p += 2)
                {
                    float y = sy(p / 10.0);
                    g.DrawLine(gp, padL, y, padL + plotW, y);
                    g.DrawString((p / 10.0).ToString("0.0", CultureInfo.InvariantCulture), Font, ab, 10, y - 7);
                }
                for (int i = 0; i < 5; i++)
                {
                    g.DrawLine(gp, xs[i], padT, xs[i], padT + plotH);
                    g.DrawString(_qLabels[i], Font, ab, xs[i] - 18, padT + plotH + 4);
                }
                g.DrawRectangle(new Pen(Color.FromArgb(203, 213, 225)), padL, padT, plotW, plotH);
                g.DrawString("Kelompok Kuantil Skor Peserta (Rendah -> Tinggi)", Font, ab, padL + plotW / 2 - 120, Height - 18);
            }

            for (int idx = 0; idx < opts.Count; idx++)
            {
                OptionStat d = opts[idx];
                Color col = OptColors[idx % OptColors.Length];
                PointF[] pts = new PointF[5];
                for (int i = 0; i < 5; i++) pts[i] = new PointF(xs[i], sy(d.QProps[i]));

                using (Pen lp = new Pen(col, d.IsKey ? 2.8f : 1.6f))
                {
                    if (!d.IsKey) lp.DashStyle = DashStyle.Dash;
                    g.DrawLines(lp, pts);
                }
                using (SolidBrush br = new SolidBrush(col))
                {
                    float rad = d.IsKey ? 4.2f : 3.0f;
                    foreach (PointF pt in pts)
                    {
                        g.FillEllipse(br, pt.X - rad, pt.Y - rad, rad * 2, rad * 2);
                        g.DrawEllipse(Pens.White, pt.X - rad, pt.Y - rad, rad * 2, rad * 2);
                    }
                    // Legend on right
                    float ly = padT + 10 + idx * 20;
                    using (Pen legPen = new Pen(col, d.IsKey ? 2.8f : 1.6f))
                    {
                        if (!d.IsKey) legPen.DashStyle = DashStyle.Dash;
                        g.DrawLine(legPen, padL + plotW + 10, ly + 6, padL + plotW + 26, ly + 6);
                    }
                    using (Font lf = new Font("Segoe UI", 8.5f, d.IsKey ? FontStyle.Bold : FontStyle.Regular))
                        g.DrawString(d.Option + (d.IsKey ? " *" : ""), lf, br, padL + plotW + 30, ly);
                }
            }
        }
    }
}
