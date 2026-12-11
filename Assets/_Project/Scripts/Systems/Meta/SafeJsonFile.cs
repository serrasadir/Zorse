using System;
using System.IO;
using UnityEngine;

namespace BlobSurvivor.Systems.Meta
{
    // Kayıt dosyası yarım yazılırsa (uygulama yazarken öldürüldü) ilerleme kaybolmasın:
    // önce .tmp'ye yazılır, sonra yer değiştirilir; önceki sağlam sürüm .bak olarak kalır.
    public static class SafeJsonFile
    {
        public static void Write(string path, string json)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(path)) File.Replace(tmp, path, path + ".bak");
            else File.Move(tmp, path);
        }

        // Asıl dosya okunamazsa .bak denenir. İkisi de yoksa/bozuksa false.
        public static bool TryRead<T>(string path, out T data, Action<string> warn = null) where T : class
        {
            if (TryParse(path, out data, warn)) return true;
            return TryParse(path + ".bak", out data, warn);
        }

        public static bool Exists(string path) => File.Exists(path) || File.Exists(path + ".bak");

        private static bool TryParse<T>(string path, out T data, Action<string> warn) where T : class
        {
            data = null;
            if (!File.Exists(path)) return false;
            try
            {
                data = JsonUtility.FromJson<T>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                warn?.Invoke($"{Path.GetFileName(path)} okunamadı: {e.Message}");
            }
            return data != null;
        }
    }
}
