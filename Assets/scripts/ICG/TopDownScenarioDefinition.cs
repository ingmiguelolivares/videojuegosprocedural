using System;

[Serializable]
public class TopDownScenarioCollection
{
    public TopDownScenarioDefinition[] scenarios;
}

[Serializable]
public class TopDownScenarioDefinition
{
    public string id;
    public string displayName;
    public int seed;
    public int mapWidth;
    public int mapHeight;
    public float terrainScale;
    public float waterLevel;
    public float sandLevel;
    public float forestChance;
    public float rockChance;
    public float flowerChance;
    public int pathThickness;
    public int tilePixelSize;
    public float pixelsPerUnit;
}
