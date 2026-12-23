using System;
using System.IO;
using UnityEngine;
using Maengnori.Core;

namespace Maengnori
{
    /// <summary>JSON 한 파일과 그 앞 저장본. 쓰다가 꺼져도 하나는 남는다.</summary>
    public static class SaveSystem
    {
        /// <summary>검증용 자동 플레이가 사용자의 저장을 건드리지 않게 이름을 바꿀 수 있다.</summary>
        public static string FileName = "maengnori.json";

        static string Path => System.IO.Path.Combine(Application.persistentDataPath, FileName);
        static string Backup => Path + ".bak";
        static string SettingsPath => System.IO.Path.ChangeExtension(Path, ".settings.json");

        public static bool Exists => File.Exists(Path) || File.Exists(Backup);

        public static SaveData Load()
        {
            return Read(Path) ?? Read(Backup);
        }

        static SaveData Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return d == null || d.version <= 0 || d.version > SaveData.CurrentVersion ? null : d;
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
                File.WriteAllText(tmp, JsonUtility.ToJson(d));
                if (File.Exists(Path))
                {
                    if (File.Exists(Backup)) File.Delete(Backup);
                    File.Move(Path, Backup);
                }
                File.Move(tmp, Path);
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
                File.WriteAllText(SettingsPath, JsonUtility.ToJson(s));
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
