using System;
using System.IO;
using UnityEngine;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>JSON 한 파일과 그 앞 저장본. 쓰다가 꺼져도 하나는 남는다.</summary>
    public static class SaveSystem
    {
        /// <summary>에디터는 이름이 다른 저장을 쓴다. 같은 폴더를 쓰므로 이름이 같으면 시험이 실제 진행을 덮는다.</summary>
        public static string FileName =
#if UNITY_EDITOR
            "editor.json";
#else
            "maengnori.json";
#endif

        // 따로 고른 저장에 아직 설정이 없을 때 본뜰 것
        static string _ownSettings;

        /// <summary>
        /// 「-save 파일」을 붙여 켜면 그 파일로 논다. 둘러보기 저장이 이렇게 열린다. 실제 기록은 건드리지 않고,
        /// 소리 크기와 글자 크기만 처음 한 번 본뜬다.
        /// </summary>
        public static void Choose(string[] args)
        {
            int at = Array.IndexOf(args, "-save");
            if (at < 0 || at + 1 >= args.Length || args[at + 1].Length == 0) return;
            _ownSettings = SettingsPath;
            FileName = args[at + 1];
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // 브라우저의 localStorage에 적는다. 적는 즉시 남아 탭을 바로 닫아도 잃지 않고, 같은 사이트 안에서는 놀이의 주소가 바뀌어도 이어진다
        static string Path => FileName;
        static bool Has(string path) => Web.Has(path);
        static string Text(string path) => Web.Read(path);
        static void Erase(string path) => Web.Erase(path);

        /// <summary>브라우저는 통째로 바꾸거나 아예 바꾸지 않는다. 지우지 않고 덮으므로 자리가 모자라도 적혀 있던 것은 남는다.</summary>
        static void Put(string path, string text, string backup = null)
        {
            string last = backup != null && Has(path) ? Text(path) : null;
            if (!Web.Write(path, text)) throw new IOException("브라우저가 기록을 받지 않습니다");
            if (last != null) Web.Write(backup, last);
        }
#else
        static string Path => System.IO.Path.Combine(Application.persistentDataPath, FileName);
        static bool Has(string path) => File.Exists(path);
        static string Text(string path) => File.ReadAllText(path);
        static void Erase(string path) => File.Delete(path);

        /// <summary>옆에 다 적은 다음 바꿔 끼운다. 적혀 있던 것은 backup으로 물린다.</summary>
        static void Put(string path, string text, string backup = null)
        {
            string tmp = path + ".tmp";
            Write(tmp, text);
            if (Has(path))
            {
                if (backup == null) Erase(path);
                else
                {
                    if (Has(backup)) Erase(backup);
                    File.Move(path, backup);
                }
            }
            File.Move(tmp, path);
        }

        /// <summary>디스크에 다 내려앉은 뒤에 돌아온다. 바꿔 끼우는 사이 전원이 나가도 빈 파일이 남지 않는다.</summary>
        static void Write(string path, string text)
        {
            var bytes = new System.Text.UTF8Encoding(false).GetBytes(text);
            using (var f = new FileStream(path, FileMode.Create, FileAccess.Write))
            {
                f.Write(bytes, 0, bytes.Length);
                f.Flush(true);
            }
        }
#endif

        static string Backup => Path + ".bak";
        static string SettingsPath => System.IO.Path.ChangeExtension(Path, ".settings.json");

        public static bool Exists => Has(Path) || Has(Backup);

        // 본 저장이 깨져 앞 저장본으로 이어 가는 중이면, 깨진 것이 앞 저장본을 덮지 않게 한다
        static bool _broken;

        public static SaveData Load()
        {
            var d = Read(Path);
            _broken = d == null && Has(Path);
            return d ?? Read(Backup);
        }

        static SaveData Read(string path)
        {
            try
            {
                if (!Has(path)) return null;
                var d = JsonUtility.FromJson<SaveData>(Text(path));
                // 알맹이가 빠진 파일은 기본값으로 읽히므로 저장한 시각이 있는지도 본다
                return d == null || d.version <= 0 || d.version > SaveData.CurrentVersion || d.savedAtUnix <= 0 ? null : d;
            }
            catch (Exception e)
            {
                Debug.LogWarning("저장을 읽지 못했습니다: " + e.Message);
                return null;
            }
        }

        public static bool Save(SaveData d)
        {
            try
            {
                d.savedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                Put(Path, JsonUtility.ToJson(d), _broken ? null : Backup);
                _broken = false;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("저장하지 못했습니다: " + e.Message);
                return false;
            }
        }

        public static SettingState LoadSettings()
        {
            try
            {
                string from = Has(SettingsPath) ? SettingsPath : _ownSettings;
                return from != null && Has(from) ? JsonUtility.FromJson<SettingState>(Text(from)) : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("설정을 읽지 못했습니다: " + e.Message);
                return null;
            }
        }

        public static void SaveSettings(SettingState s)
        {
            try
            {
                Put(SettingsPath, JsonUtility.ToJson(s));
            }
            catch (Exception e)
            {
                Debug.LogWarning("설정을 저장하지 못했습니다: " + e.Message);
            }
        }

        /// <summary>진행만 지운다. 설정은 남는다.</summary>
        public static void Delete()
        {
            try
            {
                if (Has(Path)) Erase(Path);
                if (Has(Backup)) Erase(Backup);
            }
            catch (Exception e)
            {
                Debug.LogWarning("저장을 지우지 못했습니다: " + e.Message);
            }
        }

        /// <summary>마지막 저장 뒤로 흐른 시간(초). 시계를 되돌렸으면 0.</summary>
        public static double SecondsAway(SaveData d)
        {
            if (d == null || d.savedAtUnix <= 0) return 0;
            return Math.Max(0, DateTimeOffset.UtcNow.ToUnixTimeSeconds() - d.savedAtUnix);
        }
    }
}
