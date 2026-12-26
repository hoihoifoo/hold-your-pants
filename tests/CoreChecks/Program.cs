using System;
using HoldYourPants.Core;

static class Program
{
    static int pass, fail;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) pass++; else fail++;
        Console.WriteLine((ok ? "OK   " : "FAIL ") + name + (detail == "" ? "" : "  [" + detail + "]"));
    }

    static bool Near(float a, float b, float eps = 0.01f) { return Math.Abs(a - b) <= eps; }

    static void Run(State s, float seconds, float step = 1f / 60f)
    {
        float t = 0f;
        while (t < seconds && s.Alive) { s.Tick(step); t += step; }
    }

    static int Main()
    {
        // ---- 動作表 ----
        {
            var s = new State(new Config());
            Check("0s 動作1 x1.0", s.ActionAt(0f).Id == 1 && Near(s.ActionAt(0f).Mult, 1.00f));
            Check("13s 動作2 x1.15", s.ActionAt(13f).Id == 2 && Near(s.ActionAt(13f).Mult, 1.15f));
            Check("25s 動作3 x1.30", s.ActionAt(25f).Id == 3 && Near(s.ActionAt(25f).Mult, 1.30f));
            Check("36s 回到動作1", s.ActionAt(36f).Id == 1);
            Check("46s 動作2", s.ActionAt(46f).Id == 2);
            Check("56s 動作3", s.ActionAt(56f).Id == 3);
            // 0.8 秒線性過渡
            Check("切換過渡 0.4s 中點", Near(s.ActionAt(12.4f).Blend(12.4f), 1.075f, 0.01f), s.ActionAt(12.4f).Blend(12.4f).ToString("0.000"));
            Check("切換過渡完成", Near(s.ActionAt(12.9f).Blend(12.9f), 1.15f));
        }

        // ---- 下滑速率 ----
        {
            var c = new Config { DisturbSafeMeter = 999f };
            var s = new State(c);
            Check("開局 4.0%/s", Near(s.DrainPerSecond, 4f));
            s.Meter = 100f; Run(s, 13f);
            Check("動作2 4.6%/s", Near(s.DrainPerSecond, 4.6f), s.DrainPerSecond.ToString("0.00"));
            s.Meter = 100f; Run(s, 12.1f);
            Check("動作3 5.2%/s", Near(s.DrainPerSecond, 5.2f), s.DrainPerSecond.ToString("0.00"));
            // 淨下滑：開局 10 秒扣 40（4%/s）
            var s2 = new State(new Config());
            Run(s2, 10f);
            Check("10 秒扣 40 點", Near(s2.Meter, 60f, 0.2f), s2.Meter.ToString("0.0"));
            Check("存活分 10 秒 ≈100", Near((float)s2.Score, 100f, 0.5f), s2.Score.ToString("0.0"));
        }

        // ---- 拉褲公式 ----
        {
            var s = new State(new Config());
            Check("r=0.10 → 7.6", Near(s.Pull(0.10f, false).Applied, 7.6f));
            s = new State(new Config());
            Check("r=0.20 → 11.2", Near(s.Pull(0.20f, false).Applied, 11.2f));
            s = new State(new Config());
            Check("r=0.35 → 16.6", Near(s.Pull(0.35f, false).Applied, 16.6f));
            s = new State(new Config());
            Check("r=0.45 → 18 封頂", Near(s.Pull(0.45f, false).Applied, 18f));
            s = new State(new Config());
            Check("r=0.99 clamp 0.45 → 18", Near(s.Pull(0.99f, false).Applied, 18f));
            s = new State(new Config());
            Check("快速 +2 → 20 封頂", Near(s.Pull(0.45f, true).Applied, 20f));
            s = new State(new Config());
            Check("快速中段 r=0.2 → 13.2", Near(s.Pull(0.20f, true).Applied, 13.2f));
        }

        // ---- 冷卻、連刷衰減、每秒上限 ----
        {
            var s = new State(new Config());
            s.Pull(0.2f, false);
            var r2 = s.Pull(0.2f, false);
            Check("280ms 內第二次拒絕", !r2.Accepted && r2.Reject == "cooldown", r2.Reject);
            s.Tick(0.30f);
            var r3 = s.Pull(0.2f, false);
            Check("冷卻後接受", r3.Accepted);

            s = new State(new Config());
            s.Pull(0.1f, false); s.Tick(0.30f);
            float g2 = s.Pull(0.1f, false).Applied; s.Tick(0.30f);
            float g3 = s.Pull(0.1f, false).Applied;
            Check("連刷第2次 70%", Near(g2, 7.6f * 0.7f), g2.ToString("0.00"));
            Check("連刷第3次 40%", Near(g3, 7.6f * 0.4f), g3.ToString("0.00"));

            // 停止 1.2 秒後重置
            s = new State(new Config());
            s.Pull(0.2f, false); s.Tick(1.3f);
            Check("停 1.2 秒後回復 100%", Near(s.Pull(0.2f, false).Applied, 11.2f));

            // 每秒回復上限 22：雙指快速長滑
            s = new State(new Config());
            s.Meter = 50f;
            s.Tick(0.01f);
            s.Meter = 50f;
            float before = s.Meter;
            s.Pull(0.45f, true, true); s.Tick(0.501f);
            // 已經過咗 0.x 秒，同一個整數秒內（t=0.51）
            s.Pull(0.45f, true, true);
            float gained = s.Meter - before;
            Check("每秒回復上限 22", gained <= 22.001f, gained.ToString("0.00"));

            // 雙指冷卻 0.5s
            s = new State(new Config());
            s.Pull(0.2f, false, true);
            s.Tick(0.3f);
            Check("雙指 300ms 仲冷卻", !s.Pull(0.2f, false, true).Accepted);
            s.Tick(0.25f);
            Check("雙指 550ms 可用", s.Pull(0.2f, false, true).Accepted);
        }

        // ---- Perfect Pull ----
        {
            var s = new State(new Config { HourlyCap = 100f, BaseDrain = 0f, DisturbSafeMeter = 999f });
            s.Meter = 34f;
            s.Pull(0.45f, true);            // 34 → 54 (快滑 +2)
            s.Tick(0.3f);
            Check("Perfect 未夠 65 未觸發", s.Perfects == 0, "meter=" + s.Meter.ToString("0.0"));
            s.Pull(0.45f, true);            // 54 → 68 >= 65
            Check("Perfect 觸發 +1", s.Perfects == 1 && s.Score >= 30, "meter=" + s.Meter.ToString("0.0"));
            var s2 = new State(new Config());
            s2.Meter = 50f;
            s2.Pull(0.45f, false);
            Check("安全區唔算 Perfect", s2.Perfects == 0);
        }

        // ---- 連續 5 次 +20，上限 300 ----
        {
            var s = new State(new Config());
            for (int i = 0; i < 5; i++) { s.Tick(0.3f); s.Pull(0.2f, false); }
            Check("5 次有效拉 → 連續 +20", s.Score >= 20, s.Score.ToString("0"));
        }

        // ---- 急煞 ----
        {
            var c = new Config { FirstDisturb = "brake" };
            var s = new State(c);
            float t = 0f;
            while (s.Disturb == "" && t < 20f) { s.Tick(1f / 60f); t += 1f / 60f; }
            Check("急煞預警 0.8 秒", s.Disturb == "warn:brake", s.Disturb);
            s.Tick(0.79f);
            Check("0.79 秒仲係預警", s.Disturb.StartsWith("warn:"), s.Disturb);
            s.Tick(0.02f);
            Check("0.81 秒進入急煞", s.Disturb == "brake", s.Disturb);
            Check("急煞下滑 x1.6", Near(s.DrainPerSecond, s.Action.Blend(s.Time) * 4f * 1.6f, 0.2f), s.DrainPerSecond.ToString("0.00"));
            double sc = s.Score;
            Run(s, 2.05f);
            Check("急煞完 +50", s.Score - sc > 45 && s.Disturb == "", (s.Score - sc).ToString("0"));
        }

        // ---- 鴿子 ----
        {
            var c = new Config { FirstDisturb = "pigeon" };
            var s = new State(c);
            float t = 0f;
            while (s.Disturb == "" && t < 20f) { s.Tick(1f / 60f); t += 1f / 60f; }
            Check("鴿子預警", s.Disturb == "warn:pigeon", s.Disturb);
            Run(s, 0.85f);
            Check("鴿子停低", s.Disturb == "pigeon", s.Disturb);
            float baseDrain = 4f * s.Action.Blend(s.Time);
            Check("鴿子 +1.5%/s", Near(s.DrainPerSecond, baseDrain + 1.5f, 0.2f), s.DrainPerSecond.ToString("0.00"));
            double sc = s.Score;
            Run(s, 1.0f);
            Check("鴿子 3 秒內按住可趕走", s.TapPigeon() && s.Score - sc >= 50, "left=" + s.PigeonLeft.ToString("0.0"));
            Check("鴿子已走", s.Disturb == "");

            var c2 = new Config { FirstDisturb = "pigeon" };
            var s2 = new State(c2);
            while (s2.Disturb == "") s2.Tick(1f / 60f);
            Run(s2, 0.8f + 3.3f);
            double sc2 = s2.Score;
            bool scored = s2.TapPigeon();
            Check("過 3 秒趕走冇分", !scored && s2.Score - sc2 < 1.0, "scored=" + scored);
        }

        // ---- 公平性：危急唔出新干擾 ----
        {
            var c = new Config { FirstDisturb = "brake", Seed = 7 };
            var s = new State(c);
            s.Meter = 10f;
            Run(s, 4f);
            Check("Meter<18 唔出新干擾", s.Disturb == "", s.Disturb);
        }

        // ---- 失敗 ----
        {
            var s = new State(new Config());
            Run(s, 40f);
            Check("唔拉褲 40 秒會死", !s.Alive && s.Meter == 0f, "t=" + s.Time.ToString("0.0"));
        }

        Console.WriteLine($"\n{pass} passed, {fail} failed");
        return fail == 0 ? 0 : 1;
    }
}
