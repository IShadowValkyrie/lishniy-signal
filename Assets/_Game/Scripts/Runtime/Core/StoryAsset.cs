using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Signal.Core
{
    public static class StoryAsset
    {
        private const string Prefix = "SIGNAL-STORY-1:";
        // The offline player needs this key. This protects against casual extraction only.
        private const string Key = "E03A3Fgu5vdk4j/lE3Ns0bzc7zKDQVpOtYBlCFuEkM8=";
        private const int IvSize = 16;

        public static string Read(string resource)
        {
            var asset = Resources.Load<TextAsset>(resource);
            if (asset == null) throw new InvalidOperationException("Missing story asset: " + resource);
            string text = asset.text;
            if (!text.StartsWith(Prefix, StringComparison.Ordinal)) return text;

            byte[] payload = Convert.FromBase64String(text.Substring(Prefix.Length));
            if (payload.Length <= IvSize || (payload.Length - IvSize) % IvSize != 0)
                throw new InvalidDataException("Invalid story asset: " + resource);

            using var cipher = Aes.Create();
            cipher.Key = Convert.FromBase64String(Key);
            var iv = new byte[IvSize];
            Buffer.BlockCopy(payload, 0, iv, 0, iv.Length);
            using var decryptor = cipher.CreateDecryptor(cipher.Key, iv);
            return Encoding.UTF8.GetString(decryptor.TransformFinalBlock(payload, IvSize, payload.Length - IvSize));
        }

#if UNITY_EDITOR
        public static string Pack(string text)
        {
            if (text.StartsWith(Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Story asset is already packed.");
            using var cipher = Aes.Create();
            cipher.Key = Convert.FromBase64String(Key);
            cipher.GenerateIV();
            byte[] data = Encoding.UTF8.GetBytes(text);
            using var encryptor = cipher.CreateEncryptor();
            byte[] encrypted = encryptor.TransformFinalBlock(data, 0, data.Length);
            byte[] payload = new byte[IvSize + encrypted.Length];
            Buffer.BlockCopy(cipher.IV, 0, payload, 0, IvSize);
            Buffer.BlockCopy(encrypted, 0, payload, IvSize, encrypted.Length);
            return Prefix + Convert.ToBase64String(payload);
        }
#endif
    }
}
