namespace ValHelpApi.ModuleFunRun;

/// <summary>
/// What a FunRun trophy is worth and what completing a biome's set adds: the same table as the mod's
/// TrophyData.Generated.cs, which it's copied from. The server works scores out itself.
/// </summary>
public static class FunRunScores
{
    const int AllTrophiesBonus = 50;

    public static readonly Dictionary<string, int> Trophies = new()
    {
        ["TrophyAbomination"] = 20,
        ["TrophyAsksvin"] = 50,
        ["TrophyBlob"] = 20,
        ["TrophyBlob_Frost"] = 30,
        ["TrophyBlob_Lava"] = 50,
        ["TrophyBlob_Morkhalla"] = 60,
        ["TrophyBarka"] = 60,
        ["TrophyElaking"] = 60,
        ["TrophyJotunWarrior"] = 60,
        ["TrophyJotunWitch"] = 60,
        ["TrophyMole"] = 60,
        ["TrophyMoose"] = 60,
        ["TrophySeal"] = 60,
        ["TrophyWrithan"] = 20,
        ["TrophyBoar"] = 10,
        ["TrophyBjorn"] = 20,
        ["TrophyBjornUndead"] = 30,
        ["TrophyBonemass"] = 100,
        ["TrophyBonemawSerpent"] = 50,
        ["TrophyCharredArcher"] = 50,
        ["TrophyCharredMage"] = 50,
        ["TrophyCharredMelee"] = 50,
        ["TrophyCultist"] = 30,
        ["TrophyCultist_Hildir"] = 55,
        ["TrophyDeathsquito"] = 30,
        ["TrophyDeer"] = 10,
        ["TrophyDragonQueen"] = 100,
        ["TrophyDraugr"] = 20,
        ["TrophyDraugrElite"] = 20,
        ["TrophyDvergr"] = 40,
        ["TrophyEikthyr"] = 40,
        ["TrophyFader"] = 1000,
        ["TrophyFallenValkyrie"] = 50,
        ["TrophyFenring"] = 30,
        ["TrophyFrostTroll"] = 20,
        ["TrophyGhost"] = 20,
        ["TrophyGjall"] = 40,
        ["TrophyGoblin"] = 30,
        ["TrophyGoblinBrute"] = 30,
        ["TrophyGoblinBruteBrosBrute"] = 65,
        ["TrophyGoblinBruteBrosShaman"] = 65,
        ["TrophyGoblinKing"] = 160,
        ["TrophyGoblinShaman"] = 30,
        ["TrophyGreydwarf"] = 20,
        ["TrophyGreydwarfBrute"] = 20,
        ["TrophyGreydwarfShaman"] = 20,
        ["TrophyGrowth"] = 30,
        ["TrophyHare"] = 40,
        ["TrophyHatchling"] = 30,
        ["TrophyLeech"] = 20,
        ["TrophyLox"] = 30,
        ["TrophyMorgen"] = 50,
        ["TrophyNeck"] = 10,
        ["TrophySeeker"] = 40,
        ["TrophySeekerBrute"] = 40,
        ["TrophySeekerQueen"] = 1000,
        ["TrophySerpent"] = 45,
        ["TrophySGolem"] = 30,
        ["TrophySkeleton"] = 20,
        ["TrophySkeletonHildir"] = 25,
        ["TrophySkeletonPoison"] = 20,
        ["TrophySurtling"] = 20,
        ["TrophyTheElder"] = 60,
        ["TrophyTick"] = 40,
        ["TrophyUlv"] = 30,
        ["TrophyVolture"] = 50,
        ["TrophyWolf"] = 30,
        ["TrophyWraith"] = 20,
        ["TrophyKvastur"] = 25,
    };

    static readonly (int bonus, string name, string[] set)[] Biomes =
    [
        (20, "Meadows", ["TrophyBoar", "TrophyDeer", "TrophyNeck"]),
        (40, "Forest", ["TrophyBjorn", "TrophyFrostTroll", "TrophyGhost", "TrophyGreydwarf", "TrophyGreydwarfBrute", "TrophyGreydwarfShaman", "TrophySkeleton", "TrophySkeletonPoison"]),
        (40, "Swamp", ["TrophyAbomination", "TrophyBlob", "TrophyDraugr", "TrophyDraugrElite", "TrophyLeech", "TrophySurtling", "TrophyWraith", "TrophyWrithan"]),
        (60, "Mountains", ["TrophyCultist", "TrophyFenring", "TrophyHatchling", "TrophySGolem", "TrophyUlv", "TrophyWolf"]),
        (60, "Plains", ["TrophyBjornUndead", "TrophyDeathsquito", "TrophyGoblin", "TrophyGoblinBrute", "TrophyGoblinShaman", "TrophyGrowth", "TrophyLox"]),
        (80, "Mistlands", ["TrophyDvergr", "TrophyGjall", "TrophyHare", "TrophySeeker", "TrophySeekerBrute", "TrophyTick"]),
        (100, "Ashlands", ["TrophyAsksvin", "TrophyBonemawSerpent", "TrophyCharredArcher", "TrophyCharredMage", "TrophyCharredMelee", "TrophyFallenValkyrie", "TrophyMorgen", "TrophyVolture", "TrophyBlob_Lava"]),
        (120, "DeepNorth", ["TrophyBlob_Morkhalla", "TrophyBarka", "TrophyElaking", "TrophyJotunWarrior", "TrophyJotunWitch", "TrophyMole", "TrophyMoose", "TrophySeal"]),
    ];

    /// <summary>The bosses of a Boss Run, by the mod's own keys.</summary>
    public static readonly HashSet<string> Bosses = ["eikthyr", "elder", "bonemass", "moder", "yagluth", "queen", "fader", "kall"];

    /// <summary>The bonuses these trophies earned and when, by the site's names for their pictures.</summary>
    public static IEnumerable<(string code, double t)> Bonuses(Dictionary<string, double> got)
    {
        foreach (var b in Biomes)
            if (b.set.All(got.ContainsKey)) yield return ("Bonus" + b.name, b.set.Max(c => got[c]));
        if (Trophies.Keys.All(got.ContainsKey)) yield return ("BonusAll", got.Values.Max());
    }

    public static int Score(ICollection<string> got, int deaths, int logouts, (int death, int logout) cost) =>
        got.Sum(c => Trophies.GetValueOrDefault(c)) +
        Biomes.Where(b => b.set.All(got.Contains)).Sum(b => b.bonus) +
        (Trophies.Keys.All(got.Contains) ? AllTrophiesBonus : 0) +
        deaths * cost.death + logouts * cost.logout;
}
