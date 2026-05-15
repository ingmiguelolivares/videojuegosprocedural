using System;

[Serializable]
public class Procedural3DScenarioCollection
{
    public Procedural3DScenarioDefinition[] scenarios;
}

[Serializable]
public class Procedural3DScenarioDefinition
{
    public string id;
    public string displayName;
    public string theme;
    public int seed;
    public int mapWidth;
    public int mapDepth;
    public int maxHeight;
    public float terrainScale;
    public float sandLevel;
    public float grassLevel;
    public float objectChance;
    public float treeChance;
    public float rockChance;
    public int houseCount;
}
