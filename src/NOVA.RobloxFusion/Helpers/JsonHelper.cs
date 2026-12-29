using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace NOVA.RobloxFusion.Helpers
{
    public static class JsonHelper
    {
        private static readonly JsonSerializerSettings Settings = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
            DateFormatHandling = DateFormatHandling.IsoDateFormat
        };

        // Serialises writes so two saves never share the same .tmp file.
        private static readonly SemaphoreSlim WriteLock = new(1, 1);

        public static async Task<T?> LoadAsync<T>(string path) where T : class
        {
            if (!File.Exists(path))
                return null;

            try
            {
                var json = await File.ReadAllTextAsync(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json))
                    return null;

                return JsonConvert.DeserializeObject<T>(json, Settings);
            }
            catch (JsonException)
            {
                var backupPath = path + ".corrupted." + DateTime.Now.ToString("yyyyMMddHHmmss");
                try { File.Copy(path, backupPath, true); } catch { }
                return null;
            }
        }

        public static async Task SaveAsync<T>(string path, T data)
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var json = JsonConvert.SerializeObject(data, Settings);
            var tempPath = path + ".tmp";

            await WriteLock.WaitAsync();
            try
            {
                await File.WriteAllTextAsync(tempPath, json, Encoding.UTF8);

                if (File.Exists(path))
                {
                    var bakPath = path + ".bak";
                    try { File.Copy(path, bakPath, true); } catch { }
                }

                File.Move(tempPath, path, true);
            }
            finally { WriteLock.Release(); }
        }

        public static T? Deserialize<T>(string json) where T : class
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(json, Settings);
            }
            catch
            {
                return null;
            }
        }

        public static string Serialize<T>(T data)
        {
            return JsonConvert.SerializeObject(data, Settings);
        }
    }
}
