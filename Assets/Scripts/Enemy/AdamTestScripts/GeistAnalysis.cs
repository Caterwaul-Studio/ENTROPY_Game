using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using static System.Collections.Specialized.BitVector32;
public class GeistAnalysis : MonoBehaviour
{
    [SerializeField] private bool allowHotkey = true;

    private bool visible;
    private string folder = "";
    private string marginText = "0.1";
    private string minText = "3";
    private string report = "Press Run analysis.";
    private Vector2 scroll;

    private string DefaultFolder => Path.Combine(Application.persistentDataPath, "GeistTelemetry");

    void Start() { folder = DefaultFolder; }

    void Update()
    {
        var kb = Keyboard.current;
        if (!allowHotkey || kb == null) return;
        if (kb.f9Key.wasPressedThisFrame && kb.ctrlKey.isPressed && kb.shiftKey.isPressed)
            visible = !visible;
    }

    void OnGUI()
    {
        if (!visible) return;
        float s = Mathf.Max(1f, Screen.height / 900f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float w = Screen.width / s, h = Screen.height / s;

        GUI.Box(new Rect(10, 10, w - 20, h - 20), "Geist Analysis (Ctrl+Shift+F9 to close)");
        GUILayout.BeginArea(new Rect(20, 35, w - 40, h - 60));

        GUILayout.BeginHorizontal();
        GUILayout.Label("Folder", GUILayout.Width(50));
        folder = GUILayout.TextField(folder);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("TOST margin (enc/min)", GUILayout.Width(140));
        marginText = GUILayout.TextField(marginText, GUILayout.Width(60));
        GUILayout.Label("Min encounters", GUILayout.Width(100));
        minText = GUILayout.TextField(minText, GUILayout.Width(40));
        if (GUILayout.Button("Run analysis", GUILayout.Width(120))) Run();
        GUILayout.EndHorizontal();

        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label(report);
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    #region Analysis
    private void Run()
    {
        double margin = 0.1; int minEnc = 3;
        double.TryParse(marginText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out margin);
        int.TryParse(minText, out minEnc);

        if (!Directory.Exists(folder)) { report = "Folder not found: " + folder; return; }

        var dir = new List<Session>(); var scr = new List<Session>();
        int files = 0, skippedFew = 0, bad = 0;
        foreach (string f in Directory.GetFiles(folder, "*.json"))
        {
            files++;
            Session s;
            try { s = JsonUtility.FromJson<Session>(File.ReadAllText(f)); }
            catch { bad++; continue; }
            if (s == null || s.summary == null) { bad++; continue; }
            if (s.summary.encounters < minEnc) { skippedFew++; continue; }
            (s.condition == (int)GeistCondition.Director ? dir : scr).Add(s);
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Files: {files}  unreadable: {bad}  excluded (<{minEnc} encounters): {skippedFew}");
        sb.AppendLine($"Director n={dir.Count}   Scripted n={scr.Count}");
        if (dir.Count < 2 || scr.Count < 2)
        {
            sb.AppendLine("\nNeed at least 2 participants per condition.");
            report = sb.ToString(); return;
        }

        // Manipulation check
        var d = Col(dir, x => x.fractionAttributable); var c = Col(scr, x => x.fractionAttributable);
        MWU(d, c, out _, out _, out double pG);
        sb.AppendLine($"\n[Manipulation] fractionAttributable  Director={Mean(d):F3}  Scripted={Mean(c):F3}  p(Director>Scripted)={pG:F4}");

        // Frequency equivalence
        d = Col(dir, x => x.encountersPerMinute); c = Col(scr, x => x.encountersPerMinute);
        double pT = Tost(d, c, margin);
        sb.AppendLine($"[Frequency]    encountersPerMinute   Director={Mean(d):F3}  Scripted={Mean(c):F3}  TOST p={pT:F4}  (equivalent if < .05, margin ±{margin})");

        // Primary and secondary: Director expected lower
        sb.AppendLine("\n[Primary / Secondary]  one-sided, Director < Scripted");
        Line(sb, "meanDeltaNoiseRate", Col(dir, x => x.meanDeltaNoiseRate), Col(scr, x => x.meanDeltaNoiseRate));
        Line(sb, "meanDeltaSpeed", Col(dir, x => x.meanDeltaSpeed), Col(scr, x => x.meanDeltaSpeed));
        Line(sb, "meanDeltaStillFraction", Col(dir, x => x.meanDeltaStillFraction), Col(scr, x => x.meanDeltaStillFraction));
        Line(sb, "noiseRateSlope", Col(dir, x => x.noiseRateSlope), Col(scr, x => x.noiseRateSlope));
        Line(sb, "noise 2nd - 1st half", Col(dir, x => x.noiseRateSecondHalf - x.noiseRateFirstHalf), Col(scr, x => x.noiseRateSecondHalf - x.noiseRateFirstHalf));

        // Specificity within Director
        var both = dir.FindAll(x => x.summary.nAttributable > 0 && x.summary.nNonAttributable > 0);
        sb.AppendLine($"\n[Specificity] Director participants with both arrival types: n={both.Count}");
        if (both.Count >= 5)
        {
            var a = Col(both, x => x.meanDeltaNoiseRateAttributable);
            var n = Col(both, x => x.meanDeltaNoiseRateNonAttributable);
            double p = WilcoxonLess(a, n);
            sb.AppendLine($"  attributable={Mean(a):F3}  non-attributable={Mean(n):F3}  p(attributable<non)={p:F4}");
        }
        else sb.AppendLine("  too few participants for the paired test");

        sb.AppendLine("\nNote: p-values use normal approximations. Treat results from fewer than ~8 per group as indicative only.");

        report = sb.ToString();
        try
        {
            File.WriteAllText(Path.Combine(folder, "geist_analysis.txt"), report);
            File.WriteAllText(Path.Combine(folder, "geist_participants.csv"), BuildCsv(dir, scr));
            report += "\nSaved geist_analysis.txt and geist_participants.csv to " + folder;
        }
        catch (Exception e) { report += "\nCould not save report: " + e.Message; }
    }

    private static void Line(StringBuilder sb, string name, List<double> d, List<double> c)
    {
        MWU(d, c, out double cliff, out double pL, out _);
        sb.AppendLine($"  {name,-24} Director={Mean(d),8:F3}  Scripted={Mean(c),8:F3}  p={pL:F4}  cliff_delta={cliff:F2}");
    }

    private static string BuildCsv(List<Session> dir, List<Session> scr)
    {
        var sb = new StringBuilder("participant,condition,encounters,encountersPerMinute,fractionAttributable,nAttributable,nNonAttributable,meanDeltaNoiseRate,meanDeltaSpeed,meanDeltaStillFraction,meanDeltaNoiseRateAttributable,meanDeltaNoiseRateNonAttributable,noiseRateFirstHalf,noiseRateSecondHalf,noiseRateSlope\n");
        foreach (var list in new[] { dir, scr })
            foreach (var s in list)
            {
                var m = s.summary;
                sb.AppendLine(string.Join(",", new[] {
                    s.participantId, s.condition.ToString(), m.encounters.ToString(),
                    F(m.encountersPerMinute), F(m.fractionAttributable), m.nAttributable.ToString(), m.nNonAttributable.ToString(),
                    F(m.meanDeltaNoiseRate), F(m.meanDeltaSpeed), F(m.meanDeltaStillFraction),
                    F(m.meanDeltaNoiseRateAttributable), F(m.meanDeltaNoiseRateNonAttributable),
                    F(m.noiseRateFirstHalf), F(m.noiseRateSecondHalf), F(m.noiseRateSlope) }));
            }
        return sb.ToString();
    }
    private static string F(float v) { return v.ToString("F4", System.Globalization.CultureInfo.InvariantCulture); }
    #endregion

    #region Statistics
    private static List<double> Col(List<Session> l, Func<Summary, float> f)
    {
        var r = new List<double>(); foreach (var s in l) r.Add(f(s.summary)); return r;
    }
    private static double Mean(List<double> v) { double s = 0; foreach (double x in v) s += x; return v.Count > 0 ? s / v.Count : 0; }
    private static double Var(List<double> v) { double m = Mean(v), s = 0; foreach (double x in v) s += (x - m) * (x - m); return v.Count > 1 ? s / (v.Count - 1) : 0; }

    // Average ranks with ties; tieSum = sum(t^3 - t)
    private static double[] Ranks(double[] vals, out double tieSum)
    {
        int n = vals.Length; var idx = new int[n]; for (int i = 0; i < n; i++) idx[i] = i;
        Array.Sort(idx, (x, y) => vals[x].CompareTo(vals[y]));
        var r = new double[n]; tieSum = 0; int p = 0;
        while (p < n)
        {
            int q = p; while (q + 1 < n && vals[idx[q + 1]] == vals[idx[p]]) q++;
            double avg = (p + q) / 2.0 + 1.0; double t = q - p + 1;
            for (int k = p; k <= q; k++) r[idx[k]] = avg;
            tieSum += t * t * t - t; p = q + 1;
        }
        return r;
    }

    // Mann-Whitney U (normal approx, tie and continuity corrected). a is the first sample.
    private static void MWU(List<double> a, List<double> b, out double cliff, out double pLess, out double pGreater)
    {
        int n1 = a.Count, n2 = b.Count, N = n1 + n2;
        var all = new double[N]; a.CopyTo(all, 0); b.CopyTo(all, n1);
        var r = Ranks(all, out double tie);
        double R1 = 0; for (int i = 0; i < n1; i++) R1 += r[i];
        double U1 = R1 - n1 * (n1 + 1) / 2.0, mu = n1 * n2 / 2.0;
        double var = n1 * n2 / 12.0 * ((N + 1) - tie / (N * (N - 1.0)));
        double sd = Math.Sqrt(Math.Max(var, 0));
        cliff = 2 * U1 / (n1 * (double)n2) - 1;
        if (sd <= 0) { pLess = pGreater = 1; return; }
        pLess = Phi((U1 - mu + 0.5) / sd);
        pGreater = 1 - Phi((U1 - mu - 0.5) / sd);
    }

    // Wilcoxon signed-rank, H1: a < b (normal approx)
    private static double WilcoxonLess(List<double> a, List<double> b)
    {
        var d = new List<double>();
        for (int i = 0; i < a.Count; i++) { double x = a[i] - b[i]; if (x != 0) d.Add(x); }
        int n = d.Count; if (n < 1) return 1;
        var abs = new double[n]; for (int i = 0; i < n; i++) abs[i] = Math.Abs(d[i]);
        var r = Ranks(abs, out double tie);
        double wPlus = 0; for (int i = 0; i < n; i++) if (d[i] > 0) wPlus += r[i];
        double mu = n * (n + 1) / 4.0;
        double var = n * (n + 1.0) * (2 * n + 1) / 24.0 - tie / 48.0;
        double sd = Math.Sqrt(Math.Max(var, 0)); if (sd <= 0) return 1;
        return Phi((wPlus - mu + 0.5) / sd);
    }

    // TOST for equivalence with pooled variance (same default as statsmodels ttost_ind)
    private static double Tost(List<double> a, List<double> b, double margin)
    {
        int n1 = a.Count, n2 = b.Count; double df = n1 + n2 - 2;
        double sp2 = ((n1 - 1) * Var(a) + (n2 - 1) * Var(b)) / df;
        double se = Math.Sqrt(sp2 * (1.0 / n1 + 1.0 / n2));
        double diff = Mean(a) - Mean(b);
        if (se <= 0) return Math.Abs(diff) < margin ? 0 : 1;
        double p1 = 1 - TCdf((diff + margin) / se, df);   // H0: diff <= -margin
        double p2 = TCdf((diff - margin) / se, df);       // H0: diff >= +margin
        return Math.Max(p1, p2);
    }

    private static double Phi(double z) { return 0.5 * Erfc(-z / Math.Sqrt(2)); }
    private static double Erfc(double x)   // Numerical Recipes erfcc, ~1e-7 accuracy
    {
        double z = Math.Abs(x), t = 1 / (1 + 0.5 * z);
        double r = t * Math.Exp(-z * z - 1.26551223 + t * (1.00002368 + t * (0.37409196 + t * (0.09678418 +
            t * (-0.18628806 + t * (0.27886807 + t * (-1.13520398 + t * (1.48851587 + t * (-0.82215223 + t * 0.17087277)))))))));
        return x >= 0 ? r : 2 - r;
    }

    private static double TCdf(double t, double df)
    {
        double x = df / (df + t * t), ib = 0.5 * IncBeta(df / 2, 0.5, x);
        return t > 0 ? 1 - ib : ib;
    }
    private static double LogGamma(double x)
    {
        double[] c = { 76.18009172947146, -86.50532032941677, 24.01409824083091, -1.231739572450155, 0.1208650973866179e-2, -0.5395239384953e-5 };
        double y = x, tmp = x + 5.5; tmp -= (x + 0.5) * Math.Log(tmp);
        double ser = 1.000000000190015; for (int j = 0; j < 6; j++) ser += c[j] / ++y;
        return -tmp + Math.Log(2.5066282746310005 * ser / x);
    }
    private static double BetaCF(double a, double b, double x)
    {
        const double EPS = 3e-7, FPMIN = 1e-30;
        double qab = a + b, qap = a + 1, qam = a - 1, c = 1, d = 1 - qab * x / qap;
        if (Math.Abs(d) < FPMIN) d = FPMIN; d = 1 / d; double h = d;
        for (int m = 1; m <= 200; m++)
        {
            int m2 = 2 * m;
            double aa = m * (b - m) * x / ((qam + m2) * (a + m2));
            d = 1 + aa * d; if (Math.Abs(d) < FPMIN) d = FPMIN;
            c = 1 + aa / c; if (Math.Abs(c) < FPMIN) c = FPMIN;
            d = 1 / d; h *= d * c;
            aa = -(a + m) * (qab + m) * x / ((a + m2) * (qap + m2));
            d = 1 + aa * d; if (Math.Abs(d) < FPMIN) d = FPMIN;
            c = 1 + aa / c; if (Math.Abs(c) < FPMIN) c = FPMIN;
            d = 1 / d; double del = d * c; h *= del;
            if (Math.Abs(del - 1) < EPS) break;
        }
        return h;
    }
    private static double IncBeta(double a, double b, double x)
    {
        if (x <= 0) return 0; if (x >= 1) return 1;
        double bt = Math.Exp(LogGamma(a + b) - LogGamma(a) - LogGamma(b) + a * Math.Log(x) + b * Math.Log(1 - x));
        return x < (a + 1) / (a + b + 2) ? bt * BetaCF(a, b, x) / a : 1 - bt * BetaCF(b, a, 1 - x) / b;
    }
    #endregion
}
