using System;
using System.Collections.Generic;

namespace HoldYourPants.Core
{
    /// <summary>《Hold Your Pants!》Phase 1 原型核心（零引擎依賴）。數值跟 GDD v1.1 第 2-6 章。</summary>
    public class Config
    {
        public float MeterStart = 100f;
        public float BaseDrain = 4.0f;          // %/秒
        public float PullBase = 4f, PullPerR = 36f, PullBaseCap = 18f;
        public float PullSpeedBonus = 2f, PullCap = 20f, PullMaxR = 0.45f;
        public float PullCooldown = 0.28f, DoubleCooldown = 0.50f, DoubleFactor = 1.3f;
        public float HourlyCap = 22f;           // 每秒回復上限
        public float ValidMinDistNorm = 0.0474f; // 40dp / 844pt
        public float ValidMaxTime = 0.45f, VerticalDominance = 1.2f;
        public float PerfectLow = 18f, PerfectHigh = 34f, PerfectRecover = 65f;
        public float BrakeWarn = 0.8f, BrakeLen = 2.0f, BrakeMult = 1.6f;
        public float PigeonWarn = 0.8f, PigeonBonus = 1.5f, PigeonScoreWindow = 3.0f;
        public float DisturbSafeMeter = 18f;     // 低過 18 唔出新干擾
        public float DisturbAfterSwitch = 1.5f; // 動作切換後 1.5s 唔出新干擾
        public float SameDisturbCooldown = 20f;
        public int Seed = 12345;
        public string FirstDisturb = "";   // 測試用：指定第一個干擾（"brake" / "pigeon"），之後照隨機
    }

    public class ActionDef
    {
        public int Id; public float Mult; public float Unlock;
        public ActionDef(int id, float mult, float unlock) { Id = id; Mult = mult; Unlock = unlock; }
    }

    public class ActiveAction
    {
        public int Id; public float Mult; public float Start; public float MultFrom;
        public float Blend(float t) { return t - Start >= 0.8f ? Mult : MultFrom + (Mult - MultFrom) * ((t - Start) / 0.8f); }
    }

    public class PullResult
    {
        public bool Accepted;     // 有冇計入回復（冷卻／每秒上限都會 false）
        public float Applied;     // 實際回復
        public bool Perfect;
        public bool Fast;
        public string Reject;
    }

    public class State
    {
        public Config C;
        public float Meter;
        public float Time;
        public double Score;         // 浮點累計，UI 用 (int)Score
        public bool Alive = true;
        public string Banner = ""; public float BannerUntil;
        public string FailReason = "";

        // 動作
        public ActionDef[] Actions = {
            new ActionDef(1, 1.00f, 0f), new ActionDef(2, 1.15f, 12f), new ActionDef(3, 1.30f, 24f)
        };
        public ActiveAction Action { get; private set; }
        float _lastSwitchAt = -99f;

        // 拉褲
        public float PullCooldown;   // 剩餘冷卻
        float _streakPulls; float _lastPullAt = -99f;
        int _pullCountInBurst;
        int _secondIndex = -1; float _recoveredThisSecond;
        float _streakAwarded;        // 每局連續分上限 300
        public int FastPulls, Perfects, Pulls;
        float _perfectUntil = -1f; bool _perfectPaid;

        // 干擾
        public string Disturb = "";     // "" | "warn:brake" | "brake" | "warn:pigeon" | "pigeon"
        float _disturbT, _disturbWarn, _lastBrakeAt = -99f, _lastPigeonAt = -99f;
        float _nextDisturbAt;
        System.Random _rng;
        public float PigeonLeft { get { return Disturb == "warn:pigeon" || Disturb == "pigeon" ? Math.Max(0f, C.PigeonScoreWindow - Math.Max(0f, _disturbT - _disturbWarn)) : 0f; } }
        public float BrakeLeft { get { return Disturb == "warn:brake" ? Math.Max(0f, _disturbWarn - _disturbT) : (Disturb == "brake" ? Math.Max(0f, C.BrakeLen - (_disturbT - _disturbWarn)) : 0f); } }
        public float PigeonWarnLeft { get { return Disturb == "warn:pigeon" ? Math.Max(0f, _disturbWarn - _disturbT) : 0f; } }

        public State(Config c)
        {
            C = c ?? new Config();
            _rng = new System.Random(C.Seed);
            Meter = C.MeterStart;
            Action = ActionAt(0f);
            _nextDisturbAt = 10f + (float)_rng.NextDouble() * 5f;
        }

        public ActionDef DefOf(int id) { foreach (var a in Actions) if (a.Id == id) return a; return Actions[0]; }

        /// <summary>Phase 1 動作表：0-12 #1、12-24 #2、24-35 #3，之後 1→2→3 每 10 秒輪換。</summary>
        public ActiveAction ActionAt(float t)
        {
            int id, prevId; float start;
            if (t < 12f) { id = 1; prevId = 1; start = 0f; }
            else if (t < 24f) { id = 2; prevId = 1; start = 12f; }
            else if (t < 35f) { id = 3; prevId = 2; start = 24f; }
            else
            {
                int seg = (int)((t - 35f) / 10f);
                id = (seg % 3) + 1;
                prevId = seg == 0 ? 3 : ((seg - 1) % 3) + 1;
                start = 35f + seg * 10f;
            }
            return new ActiveAction { Id = id, Mult = DefOf(id).Mult, Start = start, MultFrom = DefOf(prevId).Mult };
        }

        public float DrainPerSecond
        {
            get
            {
                float d = C.BaseDrain * Action.Blend(Time);
                if (Disturb == "brake") d *= C.BrakeMult;
                if (Disturb == "pigeon") d += C.PigeonBonus;
                return d;
            }
        }

        public void Tick(float dt)
        {
            if (!Alive || dt <= 0f) return;
            // 1) 動作推進
            float t1 = Time + dt;
            var na = ActionAt(t1);
            if (na.Id != Action.Id || na.Start != Action.Start)
            {
                if (na.Start != Action.Start) _lastSwitchAt = na.Start;
                Action = na;
            }
            Time = t1;

            // 2) 下滑
            Meter -= DrainPerSecond * dt;
            if (Meter <= 0f) { Meter = 0f; Alive = false; FailReason = "pants_down"; return; }

            // 3) 存活分
            Score += 10f * Action.Blend(Time) * dt;
            CheckPerfect();

            // 4) 冷卻
            if (PullCooldown > 0f) PullCooldown = Mathf_Max0(PullCooldown - dt);

            // 5) 干擾
            TickDisturb(dt);
        }

        void TickDisturb(float dt)
        {
            if (Disturb != "")
            {
                _disturbT += dt;
                if (Disturb.StartsWith("warn:") && _disturbT >= _disturbWarn)
                {
                    Disturb = Disturb.Substring(5);
                    _disturbT = _disturbWarn;
                    Banner = Disturb == "brake" ? "急煞！" : "鴿子！";
                    BannerUntil = Time + 1.0f;
                }
                else if (Disturb == "brake" && _disturbT - _disturbWarn >= C.BrakeLen)
                {
                    EndDisturb(); Score += 50; Banner = "捱過急煞 +50"; BannerUntil = Time + 1.2f;
                }
                return;
            }
            if (Time < _nextDisturbAt) return;
            if (Meter < C.DisturbSafeMeter) { _nextDisturbAt += 0.5f; return; }
            if (Time - _lastSwitchAt < C.DisturbAfterSwitch) { _nextDisturbAt += 0.5f; return; }
            string type = ChooseType();
            if (type == null) { _nextDisturbAt += 1f; return; }
            StartDisturb(type);
        }

        string ChooseType()
        {
            if (!string.IsNullOrEmpty(C.FirstDisturb))
            {
                string f = C.FirstDisturb; C.FirstDisturb = ""; return f;
            }
            bool brakeOk = Time - _lastBrakeAt >= C.SameDisturbCooldown;
            bool pigeonOk = Time - _lastPigeonAt >= C.SameDisturbCooldown;
            if (brakeOk && pigeonOk) return _rng.NextDouble() < 0.5 ? "brake" : "pigeon";
            if (brakeOk) return "brake";
            if (pigeonOk) return "pigeon";
            return null;
        }

        void StartDisturb(string type)
        {
            if (type == "brake") { _lastBrakeAt = Time; _disturbWarn = C.BrakeWarn; }
            else { _lastPigeonAt = Time; _disturbWarn = C.PigeonWarn; }
            Disturb = "warn:" + type; _disturbT = 0f;
            Banner = type == "brake" ? "下一站……急煞？" : "有嘢飛埋嚟……";
            BannerUntil = Time + C.PigeonWarn;
        }

        void EndDisturb()
        {
            float gap = Time < 45f ? 14f + (float)_rng.NextDouble() * 4f : (Time < 90f ? 11f + (float)_rng.NextDouble() * 4f : 9f + (float)_rng.NextDouble() * 3f);
            Disturb = ""; _disturbT = 0f; _disturbWarn = 0f; _nextDisturbAt = Time + gap;
        }

        /// <summary>玩家點鴿子。3 秒內 +50，否則趕走但唔加分。</summary>
        public bool TapPigeon()
        {
            if (Disturb != "pigeon") return false;
            bool inTime = PigeonLeft > 0f;
            if (inTime) { Score += 50; Banner = "趕走鴿子 +50"; }
            else { Banner = "太遲喇"; }
            BannerUntil = Time + 1.1f;
            EndDisturb();
            return inTime;
        }

        /// <summary>一次有效上滑。r = 上滑距離／畫面高（已 clamp 0~0.45）；fast = 尾速 &gt; 1200px/s；doubleFinger = 雙指。</summary>
        public PullResult Pull(float r, bool fast, bool doubleFinger = false)
        {
            var res = new PullResult { Fast = fast };
            if (!Alive) { res.Reject = "dead"; return res; }
            if (PullCooldown > 0f) { res.Reject = "cooldown"; return res; }

            // 連刷衰減：停止 1.2 秒重置；1 秒內第 1/2/3 次 = 100/70/40%
            if (Time - _lastPullAt > 1.2f) { _pullCountInBurst = 0; _streakPulls = 0; }
            _pullCountInBurst++;
            float decay = _pullCountInBurst <= 1 ? 1f : (_pullCountInBurst == 2 ? 0.7f : 0.4f);

            float rr = Clamp(r, 0f, C.PullMaxR);
            float baseGain = Math.Min(C.PullBase + C.PullPerR * rr, C.PullBaseCap);
            float bonus = fast ? C.PullSpeedBonus : 0f;
            float gain = Math.Min(baseGain + bonus, C.PullCap) * decay;
            if (doubleFinger) gain *= C.DoubleFactor;

            // 每秒回復上限 22
            int sec = (int)Math.Floor(Time);
            if (sec != _secondIndex) { _secondIndex = sec; _recoveredThisSecond = 0f; }
            gain = Math.Min(gain, Math.Max(0f, C.HourlyCap - _recoveredThisSecond));
            if (gain <= 0.01f) { res.Reject = "cap"; res.Applied = 0f; return res; }

            float before = Meter;
            Meter = Math.Min(100f, Meter + gain);
            _recoveredThisSecond += gain;
            _lastPullAt = Time; _streakAwarded += 0f;
            PullCooldown = doubleFinger ? C.DoubleCooldown : C.PullCooldown;
            Pulls++;
            if (fast) FastPulls++;
            // Perfect Pull：危險區（18-34）開始拉，1.5 秒內救返上 65（GDD 的「一次過」以救援串聯計）
            if (before >= C.PerfectLow && before <= C.PerfectHigh && _perfectUntil < 0f)
            {
                _perfectUntil = Time + 1.5f; _perfectPaid = false;
            }
            CheckPerfect();
            // 連續成功：每 5 次 +20，每局上限 300
            _streakPulls++;
            if (_streakPulls >= 5f && _streakAwarded < 300f)
            {
                Score += 20; _streakAwarded += 20; _streakPulls = 0;
                if (!res.Perfect) { Banner = "連續 5 次 +20"; BannerUntil = Time + 0.9f; }
            }
            res.Accepted = true; res.Applied = gain;
            return res;
        }

        void CheckPerfect()
        {
            if (_perfectUntil < 0f || _perfectPaid) return;
            if (Time > _perfectUntil) { _perfectUntil = -1f; return; }
            if (Meter >= C.PerfectRecover)
            {
                _perfectPaid = true; _perfectUntil = -1f;
                Perfects++; Score += 30; Banner = "好險！"; BannerUntil = Time + 1.0f;
            }
        }

        static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
        static float Mathf_Max0(float v) { return v > 0f ? v : 0f; }
    }
}
