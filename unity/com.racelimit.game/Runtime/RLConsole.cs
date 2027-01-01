using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace RaceLimit
{
    // Keeps every different error and warning that reaches the console while the game runs, and digs the ones from before it
    // started (importing, compiling) out of Unity's own log file, so a report from F6, or RaceLimit > Copy the console's errors,
    // says what they were.
    public static class RLConsole
    {
        public class Line { public string text, from; public LogType type; public int count; }
        public static readonly List<Line> Lines = new List<Line>();
        static readonly Dictionary<string, Line> seen = new Dictionary<string, Line>(); static readonly object key = new object(); static bool on;
        public static int Errors { get { lock (key) { int n = 0; foreach (var l in Lines) if (l.type != LogType.Warning) n++; return n; } } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Begin() { lock (key) { Lines.Clear(); seen.Clear(); } if (!on) { on = true; Application.logMessageReceivedThreaded += Hear; } }

        static void Hear(string text, string stack, LogType type)
        {
            if (type == LogType.Log || string.IsNullOrEmpty(text)) return;
            lock (key)
            {
                string k = (int)type + Same(text); Line l;
                if (!seen.TryGetValue(k, out l)) { if (Lines.Count >= 200) return; seen[k] = l = new Line { text = text.Trim(), type = type, from = Where(stack) }; Lines.Add(l); }
                l.count++;
            }
        }
        // (the same message about another object or with another number is the same message)
        static string Same(string s) { var b = new StringBuilder(); foreach (char c in s) { if (b.Length > 90) break; if (!char.IsDigit(c)) b.Append(c); } return b.ToString(); }
        static string Where(string stack)
        {
            if (string.IsNullOrEmpty(stack)) return ""; var b = new StringBuilder(); int n = 0;
            foreach (var q in stack.Split('\n')) { var t = q.Trim(); if (t == "" || t.StartsWith("UnityEngine.Debug") || t.StartsWith("UnityEngine.Logger")) continue; b.Append("      ").Append(t).Append('\n'); if (++n == 4) break; }
            return b.ToString();
        }

        public static string Text()
        {
            var b = new StringBuilder("\nTHE CONSOLE, SINCE THE GAME STARTED\n");
            lock (key)
            {
                if (Lines.Count == 0) b.Append("No errors or warnings.\n");
                foreach (bool warn in new[] { false, true }) foreach (var l in Lines) if (l.type == LogType.Warning == warn) b.Append(warn ? "Warning" : l.type.ToString()).Append(l.count > 1 ? " (" + l.count + " times): " : ": ").Append(l.text).Append('\n').Append(l.from);
            }
            b.Append("\nERRORS IN UNITY'S OWN LOG FILE\n").Append(FromFile()); return b.ToString();
        }

        // Unity's log of this run, from when it was opened: every different line that looks like an error, with the two after it
        public static string FromFile()
        {
            string path = Application.consoleLogPath; if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "No log file.\n";
            var b = new StringBuilder(); var had = new Dictionary<string, int>(); var order = new List<string>(); var full = new Dictionary<string, string>(); int lines = 0;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var r = new StreamReader(fs))
                {
                    string q, last = null; int more = 0;
                    while ((q = r.ReadLine()) != null && lines++ < 3000000)
                    {
                        if (more > 0) { more--; if (q.Trim() != "" && last != null) full[last] += "      " + Short(q) + "\n"; }
                        if (!Bad(q)) continue; string k = Same(q); int n; if (had.TryGetValue(k, out n)) { had[k] = n + 1; continue; }
                        if (order.Count >= 120) continue; had[k] = 1; order.Add(k); full[k] = Short(q) + "\n"; last = k; more = 3;
                    }
                }
            }
            catch (System.Exception e) { return "Couldn't read " + path + ": " + e.Message + "\n"; }
            if (order.Count == 0) return "None found in " + path + "\n";
            foreach (var k in order) b.Append(had[k] > 1 ? "(" + had[k] + " times) " : "").Append(full[k]); return b.ToString();
        }
        static string Short(string q) { q = q.Trim(); return q.Length > 400 ? q.Substring(0, 400) + "…" : q; }
        static bool Bad(string q)
        {
            if (q.Length < 6 || q.Length > 4000) return false; string l = q.ToLowerInvariant(); if (l.Contains("error 0x0") || l.Contains("0 errors") || l.Contains("no error") || l.Contains("licensing")) return false;
            return l.Contains("error") || l.Contains("exception") || l.Contains("failed") || l.Contains("couldn't") || l.Contains("could not") || l.Contains("is missing") || l.Contains("doesn't have a");
        }
    }
}
