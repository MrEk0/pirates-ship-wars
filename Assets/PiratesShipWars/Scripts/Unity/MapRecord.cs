using System;
using PSW.Domain;
using UnityEngine;
using Terrain = PSW.Domain.Terrain;

namespace PSW.Unity
{
    [Serializable]
    public sealed class MapRecord
    {
        public const string Key = "PSW.LastMap";

        public uint Seed;
        public int GeneratorVersion;
        public int AttemptIndex;
        public bool UsedFallback;
        public Terrain[] Cells;

        internal static void Save(GeneratedMap map)
        {
            MapRecord record = new MapRecord
            {
                Seed = map.Seed,
                GeneratorVersion = map.Version,
                AttemptIndex = map.UsedFallback ? -1 : map.Rejections.Count,
                UsedFallback = map.UsedFallback,
                Cells = new Terrain[Board.Size]
            };
            for (int cell = 0; cell < Board.Size; cell++)
            {
                record.Cells[cell] = map.Config.Board[cell];
            }

            PlayerPrefs.SetString(Key, JsonUtility.ToJson(record));
        }
    }
}
