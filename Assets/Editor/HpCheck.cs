using UnityEngine;
using HoldYourPants.Core;

public static class HpCheck
{
    public static void Run()
    {
        var s = new State(new Config());
        int frames = 0;
        while (s.Alive && frames < 60 * 45) { s.Tick(1f / 60f); frames++; }
        Debug.Log("HPCHECK alive=" + s.Alive + " time=" + s.Time.ToString("0.00") + " meter=" + s.Meter.ToString("0.00") + " score=" + s.Score.ToString("0.00"));
        var s2 = new State(new Config { DisturbSafeMeter = 999f });
        for (int i = 0; i < 600; i++) s2.Tick(1f / 60f);
        Debug.Log("HPCHECK2 time=" + s2.Time.ToString("0.00") + " score=" + s2.Score.ToString("0.00") + " meter=" + s2.Meter.ToString("0.00"));
    }
}
