using UnityEngine;
using System.Collections.Generic;

namespace RaceLimit
{
    // The radio on your screen: who's talking, in the team's colours, their words and the sound of their voice; the
    // question with its two keys; and the list of things you can say. Only drawing (the preview tool draws it too).
    public static class RadioBox
    {
        public const float Wd = 300;
        public class Entry { public string label; public TeamRadio.Wish wish; public Entry[] sub; public Entry(string l, TeamRadio.Wish w, params Entry[] s) { label = l; wish = w; sub = s.Length > 0 ? s : null; } }

        // what you can say: the things you need most are first
        public static Entry[] Menu(bool quiet, bool wet)
        {
            var tyres = new Entry("I want other tyres", TeamRadio.Wish.None, new Entry("Softs", TeamRadio.Wish.Soft), new Entry("Mediums", TeamRadio.Wish.Medium), new Entry("Hards", TeamRadio.Wish.Hard), new Entry("Inters", TeamRadio.Wish.Inter), new Entry("Full wets", TeamRadio.Wish.Wet));
            return new[]
            {
                new Entry("Where is everyone?", TeamRadio.Wish.Gaps),
                new Entry("Pit stop", TeamRadio.Wish.None, new Entry("What's the plan?", TeamRadio.Wish.Plan), new Entry("Box this lap", TeamRadio.Wish.Box), new Entry("Stay out longer", TeamRadio.Wish.Stay), tyres),
                new Entry("What's the weather doing?", TeamRadio.Wish.Weather),
                new Entry("Check my car", TeamRadio.Wish.None, new Entry("The car", TeamRadio.Wish.Check), new Entry("The tyres", TeamRadio.Wish.Tyres)),
                new Entry("Complain", TeamRadio.Wish.None, new Entry("About the car", TeamRadio.Wish.BadCar), new Entry("About the tyres", TeamRadio.Wish.BadTyres), new Entry("About another driver", TeamRadio.Wish.BadDriver)),
                new Entry("Chat", TeamRadio.Wish.None, new Entry("Say something funny", TeamRadio.Wish.Joke), new Entry("Tell me a joke", TeamRadio.Wish.TellJoke), new Entry("Thank the team", TeamRadio.Wish.Thanks), new Entry("Say sorry", TeamRadio.Wish.Sorry)),
                quiet ? new Entry("You can talk again", TeamRadio.Wish.Talk) : new Entry("Leave me alone", TeamRadio.Wish.Quiet),
            };
        }

        // where it goes: under your lap times; on a low screen, where the speedometer reaches up that far, beside them
        public static void Place(float W, float H, bool tv, out float x, out float y) { bool low = H < 760 && !tv; x = W - 24 - Wd - (low ? 196 + 12 : 0); y = tv ? 22 : low ? 70 : HudLayout.RightEnd + 12; }
        // a sentence cut into lines that fit
        static readonly List<string> lines = new List<string>(); static string cutText; static float cutW;
        static List<string> Cut(IHudPainter p, string s, HudFont f, float size, float w)
        {
            if (s == cutText && w == cutW) return lines; cutText = s; cutW = w; lines.Clear(); string at = "";
            foreach (var word in s.Split(' ')) { string t = at == "" ? word : at + " " + word; if (at != "" && p.Width(t, f, size) > w) { lines.Add(at); at = word; } else at = t; } if (at != "") lines.Add(at); return lines;
        }

        // returns how tall it is. wave: how loud, lately (0–1, newest last); show: 0–1 as it opens; yes, no: the keys, when they're asking you something (left: 0–1, how long you still have)
        public static float Talk(IHudPainter p, float x, float y, TeamInfo team, string who, string role, string text, float[] wave, float show, string yes, string no, float left)
        {
            Color ink = MenuUi.On_(team.body); const float hh = 40; var L = Cut(p, "“" + text + "”", HudFont.X800, 19, Wd - 28); float bh = 16 + L.Count * 24, all = hh + bh + (yes != null ? 46 : 0), k = 1f - (1f - show) * (1f - show);
            // the top: their name on the team's paint, and the sound of them
            p.Fill(new Rect(x, y, Wd, hh), team.body, 0); p.Fill(new Rect(x, y + hh - 4, Wd, 4), team.accent, 0);
            float nw = p.Width(who, HudFont.X800, 19); p.Text(new Rect(x + 14, y, 190, hh - 4), who, HudFont.X800, 19, ink, TextAnchor.MiddleLeft); p.Text(new Rect(x + 14 + nw + 9, y + 1, 150, hh - 4), role, HudFont.B600, 13, new Color(ink.r, ink.g, ink.b, 0.75f), TextAnchor.MiddleLeft);
            if (wave != null) { const float bw = 3, gap = 2; int n = wave.Length; float bx = x + Wd - 12 - n * (bw + gap); for (int i = 0; i < n; i++) { float h = 3 + 21 * Mathf.Clamp01(wave[i]); p.Fill(new Rect(bx + i * (bw + gap), y + (hh - 4) / 2 - h / 2, bw, h), ink, 0); } }
            // their words
            p.Fill(new Rect(x, y + hh, Wd, bh * k), HudLayout.Strip, 0); if (show < 0.6f) return all;
            for (int i = 0; i < L.Count; i++) p.Text(new Rect(x + 14, y + hh + 8 + i * 24, Wd - 20, 24), L[i], HudFont.X800, 19, HudLayout.Text, TextAnchor.MiddleLeft);
            if (yes != null)
            {
                float by = y + hh + bh; p.Fill(new Rect(x, by, Wd, 46), HudLayout.Strip, 0); Answer(p, x + 14, by + 5, yes, "Yes"); Answer(p, x + 14 + 130, by + 5, no, "No");
                p.Fill(new Rect(x, by + 43, Wd, 3), new Color(1, 1, 1, 0.16f), 0); p.Fill(new Rect(x, by + 43, Wd * Mathf.Clamp01(left), 3), team.body.grayscale < 0.18f ? HudLayout.Text : team.body, 0);
            }
            return all;
        }
        static void Answer(IHudPainter p, float x, float y, string key, string word) { float w = Mathf.Max(30, p.Width(key, HudFont.B700, 16) + 16); p.Fill(new Rect(x, y, w, 30), HudLayout.Text, 0); p.Text(new Rect(x, y, w, 30), key, HudFont.B700, 16, HudLayout.Ink, TextAnchor.MiddleCenter); p.Text(new Rect(x + w + 10, y, 80, 30), word, HudFont.B700, 17, HudLayout.Text, TextAnchor.MiddleLeft); }

        // the list (on: the one you're on)
        public static float List(IHudPainter p, float x, float y, TeamInfo team, string title, Entry[] e, int on, string key)
        {
            const float rh = 33; p.Fill(new Rect(x, y, Wd, 34), HudLayout.Strip, 0); p.Fill(new Rect(x, y, 6, 34), team.body, 0); p.Text(new Rect(x + 18, y, 200, 34), title, HudFont.X800, 17, HudLayout.Text, TextAnchor.MiddleLeft); p.Text(new Rect(x, y, Wd - 12, 34), key + " closes", HudFont.B500, 13, HudLayout.Soft, TextAnchor.MiddleRight); y += 35;
            for (int i = 0; i < e.Length; i++)
            {
                bool me = i == on; p.Fill(new Rect(x, y, Wd, rh - 1), me ? Color.white : HudLayout.Strip, 0); p.Text(new Rect(x, y, 34, rh - 1), (i + 1).ToString(), HudFont.B700, 15, me ? MenuUi.InkSoft : HudLayout.Soft, TextAnchor.MiddleCenter);
                p.Text(new Rect(x + 38, y, Wd - 60, rh - 1), e[i].label, HudFont.B600, 16, me ? MenuUi.Ink : HudLayout.Text, TextAnchor.MiddleLeft); if (e[i].sub != null) p.Text(new Rect(x, y - 2, Wd - 12, rh - 1), "›", HudFont.B700, 20, me ? MenuUi.InkSoft : HudLayout.Soft, TextAnchor.MiddleRight); y += rh;
            }
            return 35 + e.Length * rh;
        }
    }
}
