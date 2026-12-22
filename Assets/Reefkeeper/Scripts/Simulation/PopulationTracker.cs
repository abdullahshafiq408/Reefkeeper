using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Counts every species, keeps a daily history (for the graph and the "why" tooltip),
/// records the cause of every death, explains collapses, and writes a CSV log for balancing.
/// The log path is printed to the Console when the game starts.
/// </summary>
public class PopulationTracker : MonoBehaviour
{
    public class DayRecord
    {
        public int day, algae, smallFish, predators;
        public float temperature, pollution, reefHealth;
        public readonly int[,] deaths = new int[3, 6];       // [Species, DeathCause]
        public readonly List<string> notes = new List<string>();

        public int Deaths(Species s, DeathCause c) => deaths[(int)s, (int)c];
    }

    public readonly List<DayRecord> History = new List<DayRecord>();
    public int CurrentTick { get; set; }

    readonly List<Creature> living = new List<Creature>();
    readonly int[] counts = new int[3];
    public IReadOnlyList<Creature> Living => living;

    AlgaeGrowth algae;
    DayRecord pending = new DayRecord();
    string logPath;

    public int AlgaeCount => algae ? Mathf.FloorToInt(algae.Amount) : 0;

    void Awake()
    {
        algae = GetComponent<AlgaeGrowth>();
        try
        {
            logPath = Path.Combine(Application.persistentDataPath,
                $"reef_log_{System.DateTime.Now:yyyyMMdd_HHmmss}.csv");
            File.WriteAllText(logPath, "day,algae,smallFish,predators,temperature,pollution,reefHealth,deaths,notes\n");
            Debug.Log($"[Reefkeeper] Balance log: {logPath}");
        }
        catch (System.Exception e)
        {
            logPath = null;
            Debug.LogWarning("[Reefkeeper] Could not create balance log: " + e.Message);
        }
    }

    // ---------------- counting ----------------

    public void Register(Creature c)
    {
        living.Add(c);
        counts[(int)c.Species]++;
    }

    public int Count(Species s) => s == Species.Algae ? AlgaeCount : counts[(int)s];

    public List<Creature> GetLiving(Species s) => living.FindAll(c => c.Species == s);

    public void ReportDeath(Creature c, DeathCause cause)
    {
        if (living.Remove(c)) counts[(int)c.Species]--;
        pending.deaths[(int)c.Species, (int)cause]++;
    }

    /// <summary>Algae removed by events is logged as deaths so the tooltip can explain it.</summary>
    public void ReportAlgaeLoss(int amount, DeathCause cause)
    {
        if (amount > 0) pending.deaths[(int)Species.Algae, (int)cause] += amount;
    }

    /// <summary>Log an action or event so the tooltip can explain the day later.</summary>
    public void AddNote(string note) => pending.notes.Add(note);

    // ---------------- daily record ----------------

    public void RecordDay(int day, EnvironmentState env)
    {
        pending.day = day;
        pending.algae = AlgaeCount;
        pending.smallFish = Count(Species.SmallFish);
        pending.predators = Count(Species.Predator);
        pending.temperature = env.Temperature;
        pending.pollution = env.Pollution;
        pending.reefHealth = env.ReefHealth;
        History.Add(pending);
        WriteLog(pending);

        pending = new DayRecord();
        EventBus.RaisePopulationChanged();
    }

    void WriteLog(DayRecord r)
    {
        if (logPath == null) return;
        var deaths = new StringBuilder();
        for (int s = 0; s < 3; s++)
            for (int c = 0; c < 6; c++)
                if (r.deaths[s, c] > 0) deaths.Append($"{(Species)s} {(DeathCause)c}={r.deaths[s, c]};");
        try
        {
            File.AppendAllText(logPath,
                $"{r.day},{r.algae},{r.smallFish},{r.predators},{r.temperature:0.0},{r.pollution:0},{r.reefHealth:0}," +
                $"\"{deaths}\",\"{string.Join(";", r.notes)}\"\n");
        }
        catch { /* logging must never break the game */ }
    }

    // ---------------- explanations ----------------

    static string Plural(Species s) => s == Species.SmallFish ? "small fish" : s == Species.Predator ? "predators" : "algae";

    static string DeathPhrase(Species s, DeathCause c, int n)
    {
        switch (c)
        {
            case DeathCause.Eaten: return $"{n} small fish eaten by predators";
            case DeathCause.Starved: return $"{n} {Plural(s)} starved";
            case DeathCause.Pollution: return $"{n} small fish killed by pollution (70 or more)";
            case DeathCause.Natural: return $"{n} {Plural(s)} died naturally";
            case DeathCause.Event: return s == Species.Algae ? $"{n} algae destroyed by the event" : $"{n} {Plural(s)} died in the event";
            case DeathCause.Removed: return $"{n} {Plural(s)} removed by you";
        }
        return $"{n} {Plural(s)} died";
    }

    static string Change(string label, int before, int after)
    {
        int d = after - before;
        string sign = d > 0 ? "+" : "";
        return $"{label}: {before} -> {after} ({sign}{d})";
    }

    /// <summary>Plain-English explanation of one recorded day (graph point click).</summary>
    public string ExplainDay(int index)
    {
        if (index < 0 || index >= History.Count) return "";
        var r = History[index];
        if (r.day == 0) return $"The starting reef: algae {r.algae}, small fish {r.smallFish}, predators {r.predators}.\nTemperature {r.temperature:0.0}°C, pollution {r.pollution:0}, reef health {r.reefHealth:0}.";

        var p = History[index - 1];
        var sb = new StringBuilder();
        sb.AppendLine(Change("Algae", p.algae, r.algae));
        sb.AppendLine(Change("Small fish", p.smallFish, r.smallFish));
        sb.AppendLine(Change("Predators", p.predators, r.predators));

        for (int s = 0; s < 3; s++)
            for (int c = 0; c < 6; c++)
                if (r.deaths[s, c] > 0) sb.AppendLine("- " + DeathPhrase((Species)s, (DeathCause)c, r.deaths[s, c]));
        foreach (var note in r.notes) sb.AppendLine("- " + note);

        if (r.temperature >= 30f) sb.AppendLine($"- Water {r.temperature:0.0}°C (30 or more): algae grew at half speed");
        if (r.temperature >= 32f) sb.AppendLine("- Water 32°C or more: reef health -3 per day");
        if (r.pollution >= 70f) sb.AppendLine("- Pollution 70 or more: extra 5% fish deaths");
        else if (r.pollution >= 50f) sb.AppendLine("- Pollution 50 or more: reef health -1 per day");
        return sb.ToString().TrimEnd();
    }

    int SumDeaths(Species s, DeathCause c, int days)
    {
        int total = 0;
        for (int i = Mathf.Max(0, History.Count - days); i < History.Count; i++) total += History[i].Deaths(s, c);
        return total;
    }

    int MinRecent(System.Func<DayRecord, int> f, int days)
    {
        int min = int.MaxValue;
        for (int i = Mathf.Max(0, History.Count - days); i < History.Count; i++) min = Mathf.Min(min, f(History[i]));
        return min == int.MaxValue ? 0 : min;
    }

    /// <summary>Game-over explanation when a species reaches zero.</summary>
    public string ExplainExtinction(Species s, int day)
    {
        const int window = 7;
        DeathCause top = DeathCause.Natural;
        int topCount = -1;
        for (int c = 0; c < 6; c++)
        {
            int n = SumDeaths(s, (DeathCause)c, window);
            if (n > topCount) { topCount = n; top = (DeathCause)c; }
        }

        if (s == Species.SmallFish)
        {
            switch (top)
            {
                case DeathCause.Eaten:
                    return $"Small fish went extinct on Day {day}. Predators ate {topCount} of them in the last week, faster than they could breed. Removing predators earlier would have helped.";
                case DeathCause.Starved:
                    return $"Small fish went extinct on Day {day}. {topCount} starved because the algae ran low (lowest: {MinRecent(r => r.algae, window)}). Planting algae and cooling the water would have helped.";
                case DeathCause.Pollution:
                    return $"Small fish went extinct on Day {day}. Pollution stayed at 70 or more and killed {topCount} of them. Cleaning pollution earlier would have helped.";
                case DeathCause.Event:
                    return $"Small fish went extinct on Day {day}. The algae-bloom oxygen crash killed {topCount} of them.";
                default:
                    return $"Small fish went extinct on Day {day}.";
            }
        }

        if (s == Species.Predator)
        {
            switch (top)
            {
                case DeathCause.Starved:
                    return $"Predators went extinct on Day {day}. {topCount} starved because small fish fell to {MinRecent(r => r.smallFish, window)}, so the predators had nothing left to eat.";
                case DeathCause.Removed:
                    return $"Predators went extinct on Day {day}. You removed {topCount} of them and too few were left to breed (only a 10% chance per day).";
                default:
                    return $"Predators went extinct on Day {day}. Their numbers were too small to recover.";
            }
        }

        var env = GetComponent<EnvironmentState>();
        string heat = env && env.Temperature >= 30f ? ", and water above 30°C halved its growth" : "";
        return $"Algae ran out on Day {day}. {Count(Species.SmallFish)} small fish ate it faster than it could grow{heat}. Planting algae or keeping fewer fish would have helped.";
    }

    public string ExplainReefCollapse(int day, EnvironmentState env)
    {
        var sb = new StringBuilder($"Reef health reached zero on Day {day}.");
        if (env.PollutionHurtsReef) sb.Append($" Pollution was {env.Pollution:0} (50 or more takes 1 health per day).");
        if (env.HeatHurtsReef) sb.Append($" The water was {env.Temperature:0.0}°C (32 or more takes 3 health per day).");
        sb.Append(" Cleaning pollution and cooling the water protect the reef.");
        return sb.ToString();
    }
}
