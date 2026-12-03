using System;
using System.IO;
using System.Text.Json;
using AmiraFitness.Models;

namespace AmiraFitness.Data
{
    public interface IDataStore
    {
        LoadResult Load();
        void Save(AppData data);
    }

    public sealed class LoadResult
    {
        public AppData Data { get; set; }
        public string Notice { get; set; }   // null when the data loaded normally
    }

    public sealed class JsonDataStore : IDataStore
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private readonly string _path;

        public JsonDataStore(string path)
        {
            _path = path;
        }

        // A new file name keeps V3 from reading data written by the earlier versions.
        public static string DefaultPath()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AmiraFitness");
            return Path.Combine(folder, "data_v4.json");
        }

        public LoadResult Load()
        {
            if (!File.Exists(_path))
                return new LoadResult { Data = AppData.CreateDefault() };

            try
            {
                string json = File.ReadAllText(_path);
                AppData data = JsonSerializer.Deserialize<AppData>(json, Options);
                if (data == null)
                    throw new InvalidDataException("The data file is empty.");
                return new LoadResult { Data = data };
            }
            catch (Exception)
            {
                string backup = _path + ".unreadable-" + DateTime.Now.ToString("yyyyMMddHHmmss");
                string notice = "Your saved data could not be read, so Amira Fitness started with the default exercise library. ";
                try
                {
                    File.Move(_path, backup);
                    notice += "The unreadable file was kept as " + Path.GetFileName(backup) + ".";
                }
                catch (IOException)
                {
                    notice += "The unreadable file could not be moved aside.";
                }
                return new LoadResult { Data = AppData.CreateDefault(), Notice = notice };
            }
        }

        public void Save(AppData data)
        {
            // Write to a temporary file, then replace the original in one step.
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            string temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(data, Options));
            File.Move(temp, _path, true);
        }
    }
}
