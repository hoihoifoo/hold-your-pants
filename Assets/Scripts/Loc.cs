using UnityEngine;

/// <summary>極簡本地化：呢個原型全部用繁體中文。</summary>
public static class Loc
{
    public static bool IsZh { get { return true; } }
    private static Font _zh;
    public static Font ZhFont
    {
        get
        {
            if (_zh == null) _zh = Resources.Load<Font>("Fonts/cjk_round");
            return _zh;
        }
    }
}
