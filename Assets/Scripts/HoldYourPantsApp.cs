using System.Collections.Generic;
using HoldYourPants.Core;
using UnityEngine;
using UnityEngine.UI;

/// <summary>《Hold Your Pants!》Phase 1 原型 UI（程序生成，零外部素材）。</summary>
public class HoldYourPantsApp : MonoBehaviour
{
    const float DesignW = 1080f;
    float _H = 1920f;
    Canvas _canvas;
    RectTransform _root, _sceneRoot, _charRoot;
    RectTransform _pantsRt, _pigeonRt, _titleOv, _failOv;
    Image _meterFill, _dangerFrame, _pigeonBody;
    Text _scoreTxt, _timeTxt, _actionTxt, _bannerTxt, _hintTxt, _zoneTxt, _popTxt, _failScore, _failSub;
    float _popUntil; Sprite _round16, _round40, _circleSpr; Text _dbg;

    State _st;
    bool _started;
    float _failAt = -1f;
    // 手勢
    bool _down; Vector2 _downPos; float _downTime; bool _downOnPigeon;
    float _pigeonWobble;

    static readonly Color Ink = new Color(0.11f, 0.10f, 0.09f);
    static readonly Color Cream = new Color(0.95f, 0.92f, 0.84f);
    static readonly Color Green = new Color(0.20f, 0.46f, 0.27f);
    static readonly Color Red = new Color(0.70f, 0.16f, 0.13f);
    static readonly Color Tube = new Color(0.10f, 0.16f, 0.19f);

    Font Serif { get { return Resources.Load<Font>("Fonts/serif_bold") ?? Loc.ZhFont; } }
    Font Body { get { return Loc.ZhFont; } }

    void Start()
    {
        _H = Mathf.Max(1920f, Screen.height / (float)Screen.width * DesignW);
        var hEnv = System.Environment.GetEnvironmentVariable("HP_H");
        if (!string.IsNullOrEmpty(hEnv)) { float v; if (float.TryParse(hEnv, out v)) _H = v; }

        var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cgo.transform.SetParent(transform, false);
        _canvas = cgo.GetComponent<Canvas>(); _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = cgo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(DesignW, _H); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        _root = UIKit.Place(cgo.transform, 0, 0, DesignW, _H, "Root");
        _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 1f);
        _root.anchoredPosition = Vector2.zero;

        _round16 = StyleKit.Round(16); _round40 = StyleKit.Round(40); _circleSpr = UIKit.Circle();

        BuildScene();
        BuildHud();
        BuildPigeon();
        BuildTitle();
        BuildFail();
        ShowTitle();
    }

    // ================= 場景 =================
    void BuildScene()
    {
        UIKit.Rect(_root, 0, 0, DesignW, _H, new Color(0.05f, 0.08f, 0.10f), "BG");

        _sceneRoot = UIKit.Place(_root, 0, 0, DesignW, _H, "Scene");
        // 車廂牆
        UIKit.Rect(_sceneRoot, 0, 0, DesignW, _H, new Color(0.12f, 0.21f, 0.25f), "Car");
        UIKit.Rect(_sceneRoot, 0, 990, DesignW, _H - 990, new Color(0.08f, 0.13f, 0.16f), "Floor");
        UIKit.Rect(_sceneRoot, 0, 985, DesignW, 8, new Color(0.30f, 0.36f, 0.38f), "FloorEdge");
        // 車窗
        Window(30, 470, 230, 290); Window(820, 470, 230, 290);
        // 座位
        Seat(20, 790, 250, 150); Seat(810, 790, 250, 150);
        // 天花板扶手 + 吊環
        UIKit.Rect(_sceneRoot, 0, 238, DesignW, 18, new Color(0.55f, 0.58f, 0.58f), "Rail");
        for (int i = 0; i < 8; i++) Strap(150 + i * 110);
        // 告示牌
        var sign = UIKit.Rect(_sceneRoot, 60, 250, 220, 120, new Color(0.90f, 0.88f, 0.80f), "Sign");
        sign.sprite = _round16; sign.type = Image.Type.Sliced;
        var signT = UIKit.Label(sign.transform, 0, 14, 220, 46, "地下鐵", 36, Ink); signT.font = Serif; signT.fontStyle = FontStyle.Bold;
        var signT2 = UIKit.Label(sign.transform, 0, 64, 220, 36, "下一站：日常", 24, new Color(0.35f, 0.30f, 0.24f)); signT2.font = Body;

        // 大叔（pivot 中心，方便搖擺）
        float cx = 540f, cy = 300f, cw = 520f, ch = 940f;
        var rt = UIKit.Place(_sceneRoot, cx - cw / 2, cy, cw, ch, "Char");
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(cx, -(cy + ch / 2));
        _charRoot = rt;

        // 頭
        var head = UIKit.Rect(rt, cw / 2 - 68, 20, 136, 136, new Color(0.93f, 0.75f, 0.60f), "Head");
        head.sprite = _circleSpr;
        var hair = UIKit.Rect(rt, cw / 2 - 74, 6, 148, 52, new Color(0.13f, 0.11f, 0.10f), "Hair");
        hair.sprite = _round40; hair.type = Image.Type.Sliced;
        var brow = UIKit.Rect(rt, cw / 2 - 36, 96, 30, 7, new Color(0.16f, 0.12f, 0.10f), "BrowL");
        var brow2 = UIKit.Rect(rt, cw / 2 + 8, 96, 30, 7, new Color(0.16f, 0.12f, 0.10f), "BrowR");
        var moust = UIKit.Rect(rt, cw / 2 - 32, 148, 64, 14, new Color(0.16f, 0.12f, 0.10f), "Moustache");
        moust.sprite = _round16; moust.type = Image.Type.Sliced;
        // 背心 + 肚腩
        var torso = UIKit.Rect(rt, cw / 2 - 105, 168, 210, 240, new Color(0.92f, 0.90f, 0.85f), "Tank");
        torso.sprite = _round40; torso.type = Image.Type.Sliced;
        var belly = UIKit.Rect(rt, cw / 2 - 92, 300, 184, 104, new Color(0.90f, 0.72f, 0.57f), "Belly");
        belly.sprite = _round40; belly.type = Image.Type.Sliced;
        // 手臂（舉高揸吊環）
        Line(rt, cw / 2 - 88, 200, cw / 2 - 142, 40, 34, new Color(0.92f, 0.74f, 0.59f), "ArmL");
        Line(rt, cw / 2 + 88, 200, cw / 2 + 142, 40, 34, new Color(0.92f, 0.74f, 0.59f), "ArmR");
        var handL = UIKit.Rect(rt, cw / 2 - 162, 14, 44, 44, new Color(0.92f, 0.74f, 0.59f), "HandL"); handL.sprite = _circleSpr;
        var handR = UIKit.Rect(rt, cw / 2 + 118, 14, 44, 44, new Color(0.92f, 0.74f, 0.59f), "HandR"); handR.sprite = _circleSpr;

        // 腳
        UIKit.Rect(rt, cw / 2 - 90, 560, 78, 300, new Color(0.92f, 0.74f, 0.59f), "LegL");
        UIKit.Rect(rt, cw / 2 + 12, 560, 78, 300, new Color(0.92f, 0.74f, 0.59f), "LegR");
        UIKit.Rect(rt, cw / 2 - 100, 840, 96, 44, new Color(0.14f, 0.12f, 0.11f), "ShoeL");
        UIKit.Rect(rt, cw / 2 + 4, 840, 96, 44, new Color(0.14f, 0.12f, 0.11f), "ShoeR");

        // 孖煙通（永遠著住，長版）
        var box = UIKit.Rect(rt, cw / 2 - 96, 392, 192, 190, new Color(0.74f, 0.84f, 0.92f), "Boxers");
        box.sprite = _round16; box.type = Image.Type.Sliced;
        for (int i = 0; i < 5; i++)
            UIKit.Rect(rt, cw / 2 - 96, 414 + i * 34, 192, 10, new Color(0.42f, 0.56f, 0.72f, 0.9f), "Stripe");

        // 褲（會向下滑）
        var prt = UIKit.Place(rt, cw / 2 - 108, 330, 216, 330, "Pants");
        _pantsRt = prt;
        var jeans = UIKit.Rect(prt, 0, 0, 216, 330, new Color(0.23f, 0.33f, 0.50f), "Jeans");
        jeans.sprite = _round16; jeans.type = Image.Type.Sliced;
        UIKit.Rect(prt, 0, 0, 216, 34, new Color(0.15f, 0.22f, 0.34f), "Waistband");
        UIKit.Rect(prt, 0, 42, 216, 10, new Color(0.42f, 0.30f, 0.18f), "Belt");
        var btn = UIKit.Rect(prt, 92, 14, 30, 30, new Color(0.72f, 0.60f, 0.30f), "Button"); btn.sprite = _circleSpr;
        UIKit.Rect(prt, 0, 200, 12, 130, new Color(0.15f, 0.22f, 0.34f), "Seam");
    }

    void Window(float x, float y, float w, float h)
    {
        var wd = UIKit.Rect(_sceneRoot, x, y, w, h, new Color(0.55f, 0.76f, 0.82f), "Window");
        wd.sprite = _round16; wd.type = Image.Type.Sliced;
        UIKit.Rect(_sceneRoot, x + 14, y + 14, w - 28, 70, new Color(0.72f, 0.88f, 0.92f, 0.7f), "Sky");
        UIKit.Rect(_sceneRoot, x + 10, y + h - 52, w - 20, 40, new Color(0.20f, 0.30f, 0.34f), "Sill");
    }

    void Seat(float x, float y, float w, float h)
    {
        var s = UIKit.Rect(_sceneRoot, x, y, w, h, new Color(0.16f, 0.34f, 0.38f), "Seat");
        s.sprite = _round16; s.type = Image.Type.Sliced;
        UIKit.Rect(_sceneRoot, x, y + 10, w, 12, new Color(0.60f, 0.66f, 0.62f, 0.6f), "SeatTrim");
    }

    void Strap(float x)
    {
        UIKit.Rect(_sceneRoot, x, 256, 10, 54, new Color(0.62f, 0.64f, 0.64f), "StrapBand");
        var ring = UIKit.Rect(_sceneRoot, x - 26, 300, 62, 62, new Color(0.80f, 0.83f, 0.83f), "Ring");
        ring.sprite = _circleSpr;
        var hole = UIKit.Rect(_sceneRoot, x - 14, 312, 38, 38, new Color(0.12f, 0.21f, 0.25f), "RingHole");
        hole.sprite = _circleSpr;
    }

    void Line(Transform parent, float x1, float y1, float x2, float y2, float thick, Color c, string name)
    {
        var img = UIKit.Rect(parent, (x1 + x2) / 2, (y1 + y2) / 2, Vector2.Distance(new Vector2(x1, y1), new Vector2(x2, y2)), thick, c, name);
        var rt = img.rectTransform; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2((x1 + x2) / 2, -(y1 + y2) / 2);
        rt.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(y2 - y1, x2 - x1) * Mathf.Rad2Deg);
        img.sprite = _round16; img.type = Image.Type.Sliced;
    }

    // ================= HUD =================
    void BuildHud()
    {
        // 頂欄
        UIKit.Rect(_root, 0, 0, DesignW, 150, new Color(0.04f, 0.06f, 0.08f, 0.86f), "HudBg");
        _scoreTxt = UIKit.Label(_root, 40, 26, 420, 70, "分數 0", 52, Cream, TextAnchor.MiddleLeft); _scoreTxt.font = Serif;
        _actionTxt = UIKit.Label(_root, 380, 34, 380, 54, "", 38, new Color(0.95f, 0.86f, 0.60f), TextAnchor.MiddleCenter); _actionTxt.font = Serif;
        _timeTxt = UIKit.Label(_root, 720, 34, 320, 54, "0.0s", 40, new Color(0.80f, 0.82f, 0.82f), TextAnchor.MiddleRight); _timeTxt.font = Serif;

        // Meter
        var barBg = UIKit.Rect(_root, 40, 104, DesignW - 80, 46, new Color(0.16f, 0.18f, 0.20f), "MeterBg");
        barBg.sprite = _round16; barBg.type = Image.Type.Sliced;
        _meterFill = UIKit.Rect(barBg.transform, 0, 0, 0, 46, Green, "MeterFill");
        _meterFill.sprite = _round16; _meterFill.type = Image.Type.Sliced;
        // 區間刻度
        foreach (float m in new[] { 18f, 35f, 65f })
            UIKit.Rect(barBg.transform, (DesignW - 80) * m / 100f - 2, 0, 4, 46, new Color(1f, 1f, 1f, 0.35f), "Tick");
        _zoneTxt = UIKit.Label(_root, 40, 156, 320, 44, "安全", 30, new Color(0.80f, 0.86f, 0.82f), TextAnchor.MiddleLeft); _zoneTxt.font = Body;

        // 危險邊框
        _dangerFrame = UIKit.Rect(_root, 0, 0, DesignW, _H, new Color(1f, 1f, 1f, 0f), "DangerFrame");
        // 用 4 條邊
        var e = 16f; _dangerFrame.color = new Color(1f, 1f, 1f, 0f);
        UIKit.Rect(_root, 0, 0, DesignW, e, new Color(1f, 0.55f, 0.15f, 0f), "EdgeT");
        var edges = new List<Image>(); edges.Add(UIKit.Rect(_root, 0, 0, e, _H, new Color(1f, 0.55f, 0.15f, 0f), "EdgeL"));
        edges.Add(UIKit.Rect(_root, DesignW - e, 0, e, _H, new Color(1f, 0.55f, 0.15f, 0f), "EdgeR"));
        edges.Add(UIKit.Rect(_root, 0, _H - e, DesignW, e, new Color(1f, 0.55f, 0.15f, 0f), "EdgeB"));
        _edgeImgs = edges.ToArray();
        _edgeTop = _root.Find("EdgeT").GetComponent<Image>();
        _dangerFrame.gameObject.SetActive(false);

        _hintTxt = UIKit.Label(_root, 0, _H - 200, DesignW, 70, "向上滑 ＝ 拉住條褲！", 44, new Color(1f, 1f, 1f, 0.85f)); _hintTxt.font = Body;
        _bannerTxt = UIKit.Label(_root, 0, _H * 0.40f, DesignW, 96, "", 72, Color.white); _bannerTxt.font = Serif; _bannerTxt.fontStyle = FontStyle.Bold;
        _popTxt = UIKit.Label(_root, 0, _H * 0.56f, DesignW, 80, "", 62, new Color(0.75f, 1f, 0.80f)); _popTxt.font = Serif; _popTxt.fontStyle = FontStyle.Bold;
    }
    Image[] _edgeImgs; Image _edgeTop;

    // ================= 鴿子 =================
    void BuildPigeon()
    {
        var rt = UIKit.Place(_root, 0, 0, 220, 190, "Pigeon"); _pigeonRt = rt;
        var shadow = UIKit.Rect(rt, 20, 160, 180, 26, new Color(0, 0, 0, 0.35f), "PigShadow"); shadow.sprite = _circleSpr;
        var body = UIKit.Rect(rt, 10, 20, 200, 140, new Color(0.56f, 0.58f, 0.62f), "PigBody"); body.sprite = _round40; body.type = Image.Type.Sliced; _pigeonBody = body;
        var head = UIKit.Rect(rt, 140, 0, 76, 76, new Color(0.48f, 0.50f, 0.55f), "PigHead"); head.sprite = _circleSpr;
        var beak = UIKit.Rect(rt, 204, 26, 34, 16, new Color(0.88f, 0.56f, 0.20f), "PigBeak");
        var eye = UIKit.Rect(rt, 172, 18, 14, 14, new Color(0.06f, 0.06f, 0.06f), "PigEye"); eye.sprite = _circleSpr;
        var wing = UIKit.Rect(rt, 46, 40, 104, 70, new Color(0.68f, 0.70f, 0.74f), "PigWing"); wing.sprite = _round40; wing.type = Image.Type.Sliced;
        UIKit.Rect(rt, 0, 44, 40, 30, new Color(0.46f, 0.48f, 0.52f), "PigTail");
        rt.gameObject.SetActive(false);
    }

    // ================= 標題 =================
    void BuildTitle()
    {
        var ov = UIKit.Place(_root, 0, 0, DesignW, _H, "TitleOverlay"); _titleOv = ov;
        UIKit.Rect(ov, 0, 0, DesignW, _H, new Color(0.03f, 0.05f, 0.06f, 0.93f), "TitleBg");
        var t = UIKit.Label(ov, 0, _H * 0.16f, DesignW, 140, "HOLD YOUR", 110, Cream); t.font = Serif; t.fontStyle = FontStyle.Bold;
        var t2 = UIKit.Label(ov, 0, _H * 0.16f + 130, DesignW, 160, "PANTS!", 150, new Color(0.96f, 0.78f, 0.32f)); t2.font = Serif; t2.fontStyle = FontStyle.Bold;
        var sub = UIKit.Label(ov, 0, _H * 0.16f + 320, DesignW, 60, "港鐵荒謬動作小遊戲", 44, new Color(0.86f, 0.85f, 0.80f)); sub.font = Body;
        var lines = UIKit.Label(ov, 0, _H * 0.48f, DesignW, 260,
            "向上滑　＝　拉住條褲\n點按鴿子　＝　趕走佢\n急煞時　頂住！", 46, new Color(0.88f, 0.86f, 0.80f)); lines.font = Body; lines.lineSpacing = 1.4f;
        var btn = UIKit.Rect(ov, (DesignW - 560) / 2, _H * 0.68f, 560, 170, Green, "StartBtn");
        btn.sprite = _round40; btn.type = Image.Type.Sliced;
        var bt = UIKit.Label(btn.transform, 0, 0, 560, 170, "開始", 84, Cream); bt.font = Serif; bt.fontStyle = FontStyle.Bold;
        var foot = UIKit.Label(ov, 0, _H - 150, DesignW, 50, "Phase 1 原型 v0.1 · 跟 GDD v1.1", 30, new Color(0.55f, 0.56f, 0.55f)); foot.font = Body;
    }

    // ================= 失敗 =================
    void BuildFail()
    {
        var ov = UIKit.Place(_root, 0, 0, DesignW, _H, "FailOverlay"); _failOv = ov;
        UIKit.Rect(ov, 0, 0, DesignW, _H, new Color(0.02f, 0.03f, 0.04f, 0.80f), "FailDim");
        // 大鴿子遮擋
        var pig = UIKit.Place(ov, (DesignW - 560) / 2, _H * 0.08f, 560, 420, "BigPigeon");
        var pb = UIKit.Rect(pig, 40, 120, 480, 240, new Color(0.58f, 0.60f, 0.64f), "BPBody"); pb.sprite = _round40; pb.type = Image.Type.Sliced;
        var ph = UIKit.Rect(pig, 380, 60, 150, 150, new Color(0.48f, 0.50f, 0.55f), "BPHead"); ph.sprite = _circleSpr;
        var pbeak = UIKit.Rect(pig, 512, 110, 60, 26, new Color(0.88f, 0.56f, 0.20f), "BPBeak");
        var peye = UIKit.Rect(pig, 440, 98, 24, 24, new Color(0.05f, 0.05f, 0.05f), "BPEye"); peye.sprite = _circleSpr;
        var pw = UIKit.Rect(pig, 130, 180, 250, 130, new Color(0.70f, 0.72f, 0.76f), "BPWing"); pw.sprite = _round40; pw.type = Image.Type.Sliced;

        var panel = UIKit.Rect(ov, 140, _H * 0.36f, 800, 650, Cream, "FailPanel");
        panel.sprite = _round40; panel.type = Image.Type.Sliced;
        var t = UIKit.Label(panel.transform, 0, 44, 800, 120, "褲都跌埋！", 96, Red); t.font = Serif; t.fontStyle = FontStyle.Bold;
        var s = UIKit.Label(panel.transform, 0, 176, 800, 54, "大嬸：「後生仔，你條褲呀！」", 40, Ink); s.font = Body;
        _failScore = UIKit.Label(panel.transform, 0, 270, 800, 130, "分數 0", 92, Ink); _failScore.font = Serif; _failScore.fontStyle = FontStyle.Bold;
        _failSub = UIKit.Label(panel.transform, 0, 404, 800, 50, "", 36, new Color(0.34f, 0.30f, 0.24f)); _failSub.font = Body;
        var btn = UIKit.Rect(panel.transform, 160, 480, 480, 140, Green, "RetryBtn");
        btn.sprite = _round40; btn.type = Image.Type.Sliced;
        var bt = UIKit.Label(btn.transform, 0, 0, 480, 140, "再嚟一局", 72, Cream); bt.font = Serif; bt.fontStyle = FontStyle.Bold;
    }

    // ================= 流程 =================
    void ShowTitle()
    {
        _started = false; _failAt = -1f;
        _titleOv.gameObject.SetActive(true);
        _failOv.gameObject.SetActive(false);
        _pigeonRt.gameObject.SetActive(false);
        _st = null;
        _scoreTxt.text = "分數 0"; _timeTxt.text = "0.0s"; _actionTxt.text = ""; _bannerTxt.text = ""; _popTxt.text = "";
        _hintTxt.gameObject.SetActive(false);
    }

    void StartRun()
    {
        var c = new Config(); c.Seed = (System.Environment.TickCount & 0x7fffffff) % 100000;
        _st = new State(c);
        _started = true; _failAt = -1f; _down = false; _popUntil = 0f;
        _titleOv.gameObject.SetActive(false);
        _failOv.gameObject.SetActive(false);
        _pigeonRt.gameObject.SetActive(false);
        _hintTxt.gameObject.SetActive(true);
        _pantsRt.anchoredPosition = new Vector2(_pantsRt.anchoredPosition.x, -330f);
        _charRoot.localEulerAngles = Vector3.zero;
        _bannerTxt.text = ""; _popTxt.text = "";
    }

    void ShowFail()
    {
        _failScore.text = "分數 " + (int)_st.Score;
        _failSub.text = "存活 " + _st.Time.ToString("0.0") + " 秒　·　最長拉起 " + _st.Pulls + " 次　·　Perfect " + _st.Perfects;
        _failOv.gameObject.SetActive(true);
        _pigeonRt.gameObject.SetActive(false);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (_titleOv.gameObject.activeSelf)
        {
            if (Input.GetMouseButtonDown(0)) StartRun();
            return;
        }
        if (_failOv.gameObject.activeSelf)
        {
            if (Input.GetMouseButtonDown(0)) StartRun();
            return;
        }
        if (_st == null) return;

        if (_st.Alive)
        {
            _st.Tick(dt);
            HandleInput(dt);
            if (!_st.Alive) { _failAt = Time.unscaledTime; }
        }
        else if (_failAt > 0f && Time.unscaledTime - _failAt > 0.45f)
        {
            ShowFail();
        }
        Render(dt);
    }

    void HandleInput(float dt)
    {
        if (Input.GetMouseButtonDown(0))
        {
            _down = true; _downPos = (Vector2)Input.mousePosition; _downTime = Time.unscaledTime;
            _downOnPigeon = _pigeonRt.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(_pigeonRt, _downPos, null);
            return;
        }
        if (!_down) return;
        if (!Input.GetMouseButtonUp(0)) return;
        _down = false;
        Vector2 up = (Vector2)Input.mousePosition;
        Vector2 d = up - _downPos;
        float dur = Time.unscaledTime - _downTime;
        float H = Screen.height;
        float tapSlop = H * 24f / 844f;

        // 點按干擾目標：起點喺目標內、移動 < 24dp、250ms 內放手 → 點按
        bool pigeonUp = _st.Disturb == "pigeon" || _st.Disturb == "warn:pigeon";
        if (pigeonUp && _downOnPigeon && d.magnitude < tapSlop && dur < 0.25f)
        {
            if (_st.Disturb == "pigeon") _st.TapPigeon();
            return;
        }
        // 上滑拉褲
        float minDist = H * 40f / 844f;
        if (d.y >= minDist && dur <= 0.45f && d.y > 1.2f * Mathf.Abs(d.x))
        {
            float r = Mathf.Clamp01(d.y / H);
            r = Mathf.Min(r, 0.45f);
            float speed = d.y / Mathf.Max(0.001f, dur);
            bool fast = speed > 1200f * H / 844f;
            var res = _st.Pull(r, fast, false);
            if (res.Accepted)
            {
                _popTxt.text = "+" + res.Applied.ToString("0.0");
                _popUntil = Time.unscaledTime + 0.55f;
                _hintTxt.gameObject.SetActive(false);
                if (res.Perfect) _bannerTxt.text = "好險！";
            }
        }
    }

    void Render(float dt)
    {
        if (_st == null) return;
        // 分數／時間／動作
        _scoreTxt.text = "分數 " + (int)_st.Score;
        _timeTxt.text = _st.Time.ToString("0.0") + "s";
        _actionTxt.text = ActionName(_st.Action.Id) + "  x" + _st.Action.Mult.ToString("0.00");
        // Meter
        float m = Mathf.Clamp(_st.Meter, 0f, 100f);
        float w = (DesignW - 80f) * m / 100f;
        _meterFill.rectTransform.sizeDelta = new Vector2(w, 46f);
        Color zc;
        if (m >= 65f) zc = new Color(0.30f, 0.72f, 0.42f);
        else if (m >= 35f) zc = new Color(0.92f, 0.78f, 0.30f);
        else if (m >= 18f) zc = new Color(0.96f, 0.52f, 0.18f);
        else zc = new Color(0.86f, 0.22f, 0.18f);
        _meterFill.color = zc;
        _zoneTxt.text = m >= 65f ? "● 安全" : (m >= 35f ? "▲ 警戒" : (m >= 18f ? "◆ 危險" : "✚ 危急"));
        _zoneTxt.color = zc;

        // 褲位置
        float drop = (1f - m / 100f) * 300f;
        _pantsRt.anchoredPosition = new Vector2(_pantsRt.anchoredPosition.x, -330f - drop);

        // 危險邊框
        bool danger = m < 35f && _st.Alive;
        float da = danger ? (0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f)) : 0f;
        Color ec = m < 18f ? new Color(0.90f, 0.20f, 0.16f, da) : new Color(1f, 0.60f, 0.18f, da);
        if (_edgeTop != null) _edgeTop.color = ec;
        for (int i = 0; i < _edgeImgs.Length; i++) _edgeImgs[i].color = ec;

        // 角色動作：搖擺／呼吸
        if (_started && _st.Alive)
        {
            float ang = _st.Action.Id == 2 ? Mathf.Sin(_st.Time * 2.6f) * 4.2f
                      : (_st.Action.Id == 3 ? Mathf.Sin(_st.Time * 2.2f) * 2.6f : Mathf.Sin(_st.Time * 1.6f) * 1.2f);
            _charRoot.localEulerAngles = new Vector3(0, 0, ang);
            float shake = (_st.Disturb == "brake") ? Mathf.Sin(Time.unscaledTime * 55f) * 16f : 0f;
            _sceneRoot.anchoredPosition = new Vector2(shake, 0f);
            // 急煞提示：前景閃
            if (_st.Disturb == "brake")
            {
                _bannerTxt.text = "急煞！";
            }
        }
        else
        {
            _sceneRoot.anchoredPosition = Vector2.zero;
        }

        // 鴿子
        bool pigeon = _st.Disturb == "warn:pigeon" || _st.Disturb == "pigeon";
        if (pigeon)
        {
            _pigeonRt.gameObject.SetActive(true);
            float py = 630f - drop - 165f;      // 褲頭頂
            if (_st.Disturb == "warn:pigeon")
            {
                var c = _st.C;
                float k = Mathf.Clamp01(_st.PigeonWarnLeft / Mathf.Max(0.01f, c.PigeonWarn));
                py -= 240f * k;
            }
            float wob = Mathf.Sin(Time.unscaledTime * 26f) * 7f;
            _pigeonRt.anchoredPosition = new Vector2(420f + wob, -py);
            _pigeonRt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.unscaledTime * 18f) * 5f);
        }
        else _pigeonRt.gameObject.SetActive(false);

        // Banner（state banner 或 急煞）
        string bn = "";
        if (!string.IsNullOrEmpty(_st.Banner) && _st.Time < _st.BannerUntil) bn = _st.Banner;
        if (_st.Alive && _st.Disturb == "brake") bn = "急煞！";
        _bannerTxt.text = bn;
        _bannerTxt.gameObject.SetActive(bn != "");

        // 拉褲 + 數字
        if (Time.unscaledTime > _popUntil) _popTxt.text = "";
        // Perfect 已在 Pull 設定 banner
        // 提示：未拉過褲
        if (_st.Alive && _st.Pulls == 0) _hintTxt.gameObject.SetActive(true);
    }

    static string ActionName(int id)
    {
        switch (id)
        {
            case 1: return "單手吊環";
            case 2: return "雙手吊環搖擺";
            case 3: return "單腳勾環";
            default: return "動作 " + id;
        }
    }
}
