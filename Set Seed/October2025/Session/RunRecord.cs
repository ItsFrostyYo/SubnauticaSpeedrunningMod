using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ItsFrosti.SpeedrunningMod.Seeds.October2025
{
    public sealed class RunRecord
    {
        public string Seed;
        public string Game;
        public int RaceResourceWeights;
        public bool BetterRng;
        public readonly Dictionary<string, int> Events = new Dictionary<string, int>(StringComparer.Ordinal);
        public void Save(string path)
        {
            var lines = new List<string>(); lines.Add("SubnauticaSeededMod/1"); lines.Add(Game); lines.Add(Convert.ToBase64String(Encoding.UTF8.GetBytes(Seed)));
            if (BetterRng) lines.Add("@better-rng\t1");
            if (RaceResourceWeights > 0) lines.Add("@race-resource-weights\t" + RaceResourceWeights.ToString(CultureInfo.InvariantCulture));
            foreach (var item in Events) lines.Add(item.Key + "\t" + item.Value.ToString(CultureInfo.InvariantCulture));
            string temp = path + ".writing"; File.WriteAllLines(temp, lines.ToArray(), Encoding.UTF8);
            if (File.Exists(path)) { File.Copy(temp, path, true); File.Delete(temp); } else File.Move(temp, path);
        }
        public static RunRecord Load(string path, string game)
        {
            string[] lines = File.ReadAllLines(path);
            if (lines.Length < 3 || lines[0] != "SubnauticaSeededMod/1" || lines[1] != game) throw new IOException("This save uses an incompatible seeded-game version or ruleset.");
            var record = new RunRecord { Game = game, Seed = Encoding.UTF8.GetString(Convert.FromBase64String(lines[2])) };
            if (record.Seed.Length == 0 || record.Seed.Length > 128) throw new IOException("The saved seed is invalid.");
            for (int i = 3; i < lines.Length; i++)
            {
                string[] parts = lines[i].Split('\t'); int count;
                if (parts.Length != 2 || parts[0].Length == 0 || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out count) || count < 0) throw new IOException("Invalid saved seeded event counter.");
                if (parts[0] == "@better-rng")
                {
                    if (count != 1) throw new IOException("Unsupported October BetterRNG profile.");
                    record.BetterRng = true;
                }
                else if (parts[0] == "@race-resource-weights")
                {
                    if (count < 1 || count > SubnauticaSpeedrunSeeding.OctoberRace.ResourceRevision) throw new IOException("Unknown October race resource weights.");
                    record.RaceResourceWeights = count;
                }
                else if (parts[0] == "@speedrunning-ruleset")
                {
                    throw new IOException("This race profile belongs to a different game version.");
                }
                else record.Events.Add(parts[0], count);
            }
            if (record.BetterRng && record.RaceResourceWeights != 0)
                throw new IOException("Conflicting October world profiles.");
            return record;
        }
    }
}
