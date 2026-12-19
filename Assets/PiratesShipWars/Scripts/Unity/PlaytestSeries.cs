#if UNITY_EDITOR
using System;
using System.IO;
using PSW.Domain;

namespace PSW.Unity
{
    internal static class PlaytestSeries
    {
        internal const int Matches = 40;
        internal const string DirectoryPath = "TestResults/M4/Fleets";
        internal const string ResultsPath = DirectoryPath + "/Human.csv";

        internal static uint Seed(int slot) => (uint)(slot / 2);

        internal static Team Initiative(int slot)
        {
            // Alternate which side starts the first game on an unfamiliar map.
            return (slot + Seed(slot)) % 2 == 0 ? Team.A : Team.B;
        }

        internal static int Count(string path)
        {
            if (!File.Exists(path))
            {
                return 0;
            }

            string[] lines = File.ReadAllLines(path);
            if (lines.Length < 2 || lines.Length > Matches + 1 || lines[0] != MatchMetrics.Header)
            {
                throw new IOException("Формат таблицы не совпадает с текущей серией.");
            }

            for (int i = 1; i < lines.Length; i++)
            {
                Validate(i - 1, lines[i]);
            }

            return lines.Length - 1;
        }

        private static void Validate(int slot, string row)
        {
            string prefix = $"HumanVsBot,{Seed(slot)},{MapGenerator.Version},{Initiative(slot)},";
            if (!row.StartsWith(prefix, StringComparison.Ordinal)
                || row.Split(',').Length != MatchMetrics.Header.Split(',').Length)
            {
                throw new IOException($"Проверьте строку партии {slot + 1} в таблице.");
            }
        }

        internal static void Save(string path, int slot, MatchMetrics metrics)
        {
            string row = metrics.Csv(true);
            if (slot < 0 || slot >= Matches || Count(path) != slot)
            {
                throw new IOException("Номер партии не совпадает с текущей серией.");
            }

            Validate(slot, row);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                string prefix = slot == 0 ? MatchMetrics.Header : File.ReadAllText(path).TrimEnd('\r', '\n');
                File.WriteAllText(temp, prefix + Environment.NewLine + row + Environment.NewLine);
                if (slot == 0)
                {
                    File.Move(temp, path);
                }
                else
                {
                    File.Replace(temp, path, null);
                }
            }
            finally
            {
                File.Delete(temp);
            }
        }
    }
}
#endif
