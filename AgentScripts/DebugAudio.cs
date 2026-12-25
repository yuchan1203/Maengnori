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
        Save(all, path);
    }

    static void Save(List<float> all, string path)
    {
        int rate = AudioSettings.outputSampleRate;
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
    /// <summary>정한 이름으로 정한 만큼 받는다. 받는 동안 스피커에서는 소리가 나지 않는다. script run의 --args로 부른다.</summary>
    public static string Into(string name, float seconds) { GameHost.I.StartCoroutine(Hush(seconds, "Captures/" + name + ".wav")); return "ok"; }

    /// <summary>귀에 닿기 바로 앞에서 소리를 담고, 스피커로는 고요만 보낸다.</summary>
    sealed class Ear : MonoBehaviour
    {
        public readonly List<float> All = new List<float>();

        void OnAudioFilterRead(float[] data, int channels)
        {
            lock (All) All.AddRange(data);
            System.Array.Clear(data, 0, data.Length);
        }
    }

    static IEnumerator Hush(float seconds, string path)
    {
        // look.sh가 에디터의 소리를 꺼 두면 담을 것도 없으므로 그동안만 켠다
        bool was = UnityEditor.EditorUtility.audioMasterMute;
        var ear = Object.FindFirstObjectByType<AudioListener>().gameObject.AddComponent<Ear>();
        yield return null;
        UnityEditor.EditorUtility.audioMasterMute = false;
        yield return new WaitForSecondsRealtime(seconds);
        UnityEditor.EditorUtility.audioMasterMute = was;
        yield return new WaitForSecondsRealtime(0.2f);
        var all = new List<float>();
        lock (ear.All) all.AddRange(ear.All);
        Object.Destroy(ear);
        Save(all, path);
    }

    public static string Info()
    {
        int on = 0;
        string s = "";
        foreach (var a in GameHost.I.Audio.GetComponentsInChildren<AudioSource>())
            if (a.isPlaying) { on++; if (a.loop) s += a.gameObject.name + "=" + (a.clip ? a.clip.name : "-") + "@" + a.volume.ToString("0.00") + " "; }
        return "playing " + on + " | " + s + "| dsp " + AudioSettings.dspTime.ToString("0.0") + " mute " + UnityEditor.EditorUtility.audioMasterMute + " cfg " + AudioSettings.GetConfiguration().numRealVoices;
    }
}
