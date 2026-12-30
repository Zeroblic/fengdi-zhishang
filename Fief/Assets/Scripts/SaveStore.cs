using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Fief
{
    public sealed class SavedGame
    {
        public Chapter Chapter { get; }
        public string Name { get; }
        public bool Legacy { get; }
        public bool ReportPending { get; }
        public DateTime SavedAt { get; }

        internal SavedGame(Chapter chapter, string name, bool report, DateTime when, bool legacy)
        {
            Chapter = chapter;
            Name = name;
            ReportPending = report;
            SavedAt = when;
            Legacy = legacy;
        }
    }

    // Slot 0 is reserved for post-settlement checkpoints. Filenames never use player input.
    public sealed class SaveStore
    {
        const int Version = Chapter.SaveVersion, MaxBytes = 8 * 1024 * 1024;
        public const int Slots = 4;
        readonly string directory;
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        [Serializable]
        sealed class Envelope
        {
            public int version;
            public string sha256, payload;
        }

        [Serializable]
        sealed class Data
        {
            public long savedUtc;
            public string name;
            public bool reportPending;
            public ChapterState state;
        }

        public SaveStore(string directory) => this.directory = directory;
        public string PathFor(int slot)
        {
            if (slot < 0 || slot >= Slots) throw new ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(directory, slot == 0 ? "auto.json" : $"slot-{slot}.json");
        }

        static string Digest(string payload)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Utf8.GetBytes(payload)));
        }

        public SavedGame Read(int slot, bool backup = false) =>
            Decode(PathFor(slot) + (backup ? ".bak" : ""));

        static SavedGame Decode(string path)
        {
            long bytes = new FileInfo(path).Length;
            if (bytes < 1 || bytes > MaxBytes) throw new InvalidDataException("存档长度异常");
            try
            {
                var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(path, Utf8));
                if (envelope == null || (envelope.version < 1 || envelope.version > Version))
                    throw new InvalidDataException("存档版本不支持");
                if (string.IsNullOrEmpty(envelope.payload) || Digest(envelope.payload) != envelope.sha256)
                    throw new InvalidDataException("存档校验失败");
                var data = JsonUtility.FromJson<Data>(envelope.payload);
                if (data == null || string.IsNullOrWhiteSpace(data.name) || data.name.Length > 8 ||
                    data.savedUtc <= 0 || data.state == null)
                    throw new InvalidDataException("存档信息不完整");
                var ch = Chapter.Restore(data.state, envelope.version);
                if (data.reportPending && !ch.IsReport) throw new InvalidDataException("复盘月份不符");
                return new SavedGame(ch, data.name, data.reportPending, new DateTime(data.savedUtc, DateTimeKind.Utc), envelope.version == 1);
            }
            catch (ArgumentException e)
            {
                throw new InvalidDataException("存档格式异常", e);
            }
        }

        public void Write(int slot, Chapter chapter, string manorName, bool reportPending = false)
        {
            string path = PathFor(slot);
            var data = new Data { savedUtc = DateTime.UtcNow.Ticks, name = manorName,
                reportPending = reportPending, state = chapter.Capture() };
            string payload = JsonUtility.ToJson(data);
            var json = JsonUtility.ToJson(new Envelope { version = Version, payload = payload, sha256 = Digest(payload) });
            byte[] bytes = Utf8.GetBytes(json);
            Directory.CreateDirectory(directory);
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    output.Write(bytes, 0, bytes.Length);
                    output.Flush(true);
                }
                Decode(temp); // Only replace a playable save after verifying the new file.
                if (!File.Exists(path)) File.Move(temp, path);
                else
                {
                    string backup = path + ".bak";
                    try { Decode(path); }
                    catch (InvalidDataException) { backup = null; } // keep the last good backup
                    File.Replace(temp, path, backup);
                }
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
