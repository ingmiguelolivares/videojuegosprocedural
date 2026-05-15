using System;

[Serializable]
public class GemHunterProceduralLevelCollection
{
    public GemHunterProceduralLevelDefinition[] levels;
}

[Serializable]
public class GemHunterProceduralLevelDefinition
{
    public string id;
    public string displayName;
    public string shape;
    public int seed;
    public int width;
    public int height;
    public int maxMove;
    public int lowMoveTrigger;
    public float holeChance;
    public float crateChance;
    public float blockerChance;
    public string[] boardRows;
    public string[] logicRows;
    public int[] goalGemIndices;
    public int[] goalCounts;
}

public static class GemHunterProceduralLevelRuntime
{
    public static GemHunterProceduralLevelDefinition SelectedLevel { get; private set; }
    public static string ReturnMenuSceneName { get; private set; } = "2Dprocedural";

    public static void Select(GemHunterProceduralLevelDefinition level, string returnMenuSceneName = "2Dprocedural")
    {
        SelectedLevel = level;
        ReturnMenuSceneName = string.IsNullOrWhiteSpace(returnMenuSceneName) ? "2Dprocedural" : returnMenuSceneName;
    }
}
