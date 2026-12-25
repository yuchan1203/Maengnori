using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Maengnori;

/// <summary>게임이 실제로 내는 소리를 파일로 받아 음량과 넘침을 잰다.</summary>
public static class DebugAudio
{
    // 매 프레임 갓 나간 소리를 dspTime이 흐른 만큼 잘라 이어 붙인다
    static IEnumerator Take(float seconds, string path)
    {
        int rate = AudioSettings.outputSampleRate;
        var all = new List<float>();
        var l = new float[8192];
        var r = new float[8192];
        double was = AudioSettings.dspTime, end = was + seconds;
        while (AudioSettings.dspTime < end)
        {
            yield return null;
            double now = AudioSettings.dspTime;
            int n = (int)System.Math.Round((now - was) * rate);
            if (n <= 0) continue;
            was = now;
            AudioListener.GetOutputData(l, 0);
            AudioListener.GetOutputData(r, 1);
            n = Mathf.Min(n, l.Length);
            for (int i = l.Length - n; i < l.Length; i++) { all.Add(l[i]); all.Add(r[i]); }
        }
        using (var w = new BinaryWriter(File.Create(path)))
        {
            int bytes = all.Count * 4;
            w.Write(0x46464952); w.Write(36 + bytes); w.Write(0x45564157);
            w.Write(0x20746d66); w.Write(16); w.Write((short)3); w.Write((short)2);
            w.Write(rate); w.Write(rate * 8); w.Write((short)8); w.Write((short)32);
            w.Write(0x61746164); w.Write(bytes);
            foreach (float f in all) w.Write(f);
        }
        Debug.Log("[소리] " + path + " " + all.Count / 2f / rate + "s");
    }

    public static string Ten() { GameHost.I.StartCoroutine(Take(10, "Captures/audio.wav")); return "ok"; }
    public static string Long() { GameHost.I.StartCoroutine(Take(28, "Captures/audio.wav")); return "ok"; }
    /// <summary>정한 이름으로 정한 만큼 받는다. script run의 --args로 부른다.</summary>
    public static string Into(string name, float seconds) { GameHost.I.StartCoroutine(Take(seconds, "Captures/" + name + ".wav")); return "ok"; }
    public static string Info()
    {
        int on = 0;
        string s = "";
        foreach (var a in GameHost.I.Audio.GetComponentsInChildren<AudioSource>())
            if (a.isPlaying) { on++; if (a.loop) s += a.gameObject.name + "=" + (a.clip ? a.clip.name : "-") + "@" + a.volume.ToString("0.00") + " "; }
        return "playing " + on + " | " + s + "| dsp " + AudioSettings.dspTime.ToString("0.0") + " mute " + UnityEditor.EditorUtility.audioMasterMute + " cfg " + AudioSettings.GetConfiguration().numRealVoices;
    }
}
