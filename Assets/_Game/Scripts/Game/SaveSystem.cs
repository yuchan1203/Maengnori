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

        static string Path => System.IO.Path.Combine(Application.persistentDataPath, FileName);
        static string Backup => Path + ".bak";
        static string SettingsPath => System.IO.Path.ChangeExtension(Path, ".settings.json");

        public static bool Exists => File.Exists(Path) || File.Exists(Backup);

        // 본 저장이 깨져 앞 저장본으로 이어 가는 중이면, 깨진 것이 앞 저장본을 덮지 않게 한다
        static bool _broken;

        public static SaveData Load()
        {
            var d = Read(Path);
            _broken = d == null && File.Exists(Path);
            return d ?? Read(Backup);
        }

        static SaveData Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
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
                string tmp = Path + ".tmp";
                Write(tmp, JsonUtility.ToJson(d));
                if (File.Exists(Path))
                {
                    if (_broken) File.Delete(Path);
                    else
                    {
                        if (File.Exists(Backup)) File.Delete(Backup);
                        File.Move(Path, Backup);
                    }
                }
                File.Move(tmp, Path);
                _broken = false;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("저장하지 못했습니다: " + e.Message);
                return false;
            }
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

        public static SettingState LoadSettings()
        {
            try
            {
                return File.Exists(SettingsPath) ? JsonUtility.FromJson<SettingState>(File.ReadAllText(SettingsPath)) : null;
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
                string tmp = SettingsPath + ".tmp";
                Write(tmp, JsonUtility.ToJson(s));
                if (File.Exists(SettingsPath)) File.Delete(SettingsPath);
                File.Move(tmp, SettingsPath);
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
                if (File.Exists(Path)) File.Delete(Path);
                if (File.Exists(Backup)) File.Delete(Backup);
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
