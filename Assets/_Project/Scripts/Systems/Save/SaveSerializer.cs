using System;
using System.Collections.Generic;
using System.Globalization;

namespace CyberInvasion
{
    /// <summary>
    /// SaveData ↔ JSON（SRS §6 欄位與巢狀結構）。用 MiniJson，不需要額外套件。
    /// 讀取時容錯：缺少的欄位用預設值、型別不對的欄位略過；整份不是合法 JSON 才算損壞（丟出 FormatException）。
    /// </summary>
    public static class SaveSerializer
    {
        public static string ToJson(SaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            var root = new Dictionary<string, object>();
            root["saveVersion"] = data.saveVersion ?? SaveData.CurrentVersion;

            var progress = new Dictionary<string, object>();
            progress["levelsCleared"] = data.progress.levelsCleared;
            root["progress"] = progress;

            var player = new Dictionary<string, object>();
            player["energyCores"] = data.playerData.energyCores;
            player["cyberChips"] = data.playerData.cyberChips;
            player["unlockedSkills"] = Copy(data.playerData.unlockedSkills);
            player["bestRank"] = Copy(data.playerData.bestRank);
            player["bestTimeSec"] = Copy(data.playerData.bestTimeSec);
            player["kills"] = Copy(data.playerData.kills);
            player["achievements"] = Copy(data.playerData.achievements);
            player["seen"] = Copy(data.playerData.seen);
            root["playerData"] = player;

            var settings = new Dictionary<string, object>();
            settings["masterVolume"] = data.settings.masterVolume;
            settings["bloomEnabled"] = data.settings.bloomEnabled;
            settings["musicVolume"] = data.settings.musicVolume;
            settings["sfxVolume"] = data.settings.sfxVolume;
            settings["screenShake"] = data.settings.screenShake;
            root["settings"] = settings;

            return MiniJson.Serialize(root);
        }

        /// <summary>解析 JSON；不是合法 JSON 或最外層不是物件時丟出 FormatException。</summary>
        public static SaveData FromJson(string json)
        {
            var root = MiniJson.Parse(json) as Dictionary<string, object>;
            if (root == null)
            {
                throw new FormatException("存檔最外層必須是 JSON 物件");
            }

            SaveMigration.Upgrade(root); // 舊版逐步升級；無法升級時丟出 SaveVersionException（FR-6.2）

            SaveData data = SaveData.CreateDefault();
            data.saveVersion = GetString(root, "saveVersion", SaveData.CurrentVersion);

            Dictionary<string, object> progress = GetObject(root, "progress");
            if (progress != null)
            {
                data.progress.levelsCleared = Math.Max(0, GetInt(progress, "levelsCleared", 0));
            }

            Dictionary<string, object> player = GetObject(root, "playerData");
            if (player != null)
            {
                data.playerData.energyCores = Math.Max(0, GetInt(player, "energyCores", 0));
                data.playerData.cyberChips = Math.Max(0, GetInt(player, "cyberChips", 0));
                data.playerData.unlockedSkills = ReadIntMap(GetObject(player, "unlockedSkills"));
                data.playerData.bestRank = ReadStringMap(GetObject(player, "bestRank"));
                data.playerData.bestTimeSec = ReadIntMap(GetObject(player, "bestTimeSec"));

                // 以下三欄是後來加的；舊存檔沒有時為空，不需要升級版本
                data.playerData.kills = ReadIntMap(GetObject(player, "kills"));
                data.playerData.achievements = ReadIntMap(GetObject(player, "achievements"));
                data.playerData.seen = ReadIntMap(GetObject(player, "seen"));
            }

            Dictionary<string, object> settings = GetObject(root, "settings");
            if (settings != null)
            {
                data.settings.masterVolume = Clamp01((float)GetDouble(settings, "masterVolume", data.settings.masterVolume));
                data.settings.bloomEnabled = GetBool(settings, "bloomEnabled", data.settings.bloomEnabled);
                data.settings.musicVolume = Clamp01((float)GetDouble(settings, "musicVolume", data.settings.musicVolume));
                data.settings.sfxVolume = Clamp01((float)GetDouble(settings, "sfxVolume", data.settings.sfxVolume));
                data.settings.screenShake = GetBool(settings, "screenShake", data.settings.screenShake);
            }

            return data;
        }

        private static Dictionary<string, object> Copy<T>(Dictionary<string, T> source)
        {
            var result = new Dictionary<string, object>();
            if (source == null)
            {
                return result;
            }

            foreach (KeyValuePair<string, T> pair in source)
            {
                result[pair.Key] = pair.Value;
            }

            return result;
        }

        private static Dictionary<string, int> ReadIntMap(Dictionary<string, object> source)
        {
            var result = new Dictionary<string, int>();
            if (source == null)
            {
                return result;
            }

            foreach (KeyValuePair<string, object> pair in source)
            {
                double number;
                if (TryNumber(pair.Value, out number))
                {
                    result[pair.Key] = (int)Math.Round(number);
                }
            }

            return result;
        }

        private static Dictionary<string, string> ReadStringMap(Dictionary<string, object> source)
        {
            var result = new Dictionary<string, string>();
            if (source == null)
            {
                return result;
            }

            foreach (KeyValuePair<string, object> pair in source)
            {
                var text = pair.Value as string;
                if (text != null)
                {
                    result[pair.Key] = text;
                }
            }

            return result;
        }

        private static Dictionary<string, object> GetObject(Dictionary<string, object> source, string key)
        {
            object value;
            return source.TryGetValue(key, out value) ? value as Dictionary<string, object> : null;
        }

        private static string GetString(Dictionary<string, object> source, string key, string fallback)
        {
            object value;
            var text = source.TryGetValue(key, out value) ? value as string : null;
            return text ?? fallback;
        }

        private static int GetInt(Dictionary<string, object> source, string key, int fallback)
        {
            double number;
            object value;
            if (source.TryGetValue(key, out value) && TryNumber(value, out number))
            {
                return (int)Math.Round(number);
            }

            return fallback;
        }

        private static double GetDouble(Dictionary<string, object> source, string key, double fallback)
        {
            double number;
            object value;
            if (source.TryGetValue(key, out value) && TryNumber(value, out number))
            {
                return number;
            }

            return fallback;
        }

        private static bool GetBool(Dictionary<string, object> source, string key, bool fallback)
        {
            object value;
            if (source.TryGetValue(key, out value) && value is bool)
            {
                return (bool)value;
            }

            return fallback;
        }

        private static bool TryNumber(object value, out double number)
        {
            if (value is double)
            {
                number = (double)value;
                return !double.IsNaN(number) && !double.IsInfinity(number);
            }

            var text = value as string;
            if (text != null)
            {
                return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
            }

            number = 0d;
            return false;
        }

        private static float Clamp01(float value)
        {
            return value < 0f ? 0f : (value > 1f ? 1f : value);
        }
    }
}
