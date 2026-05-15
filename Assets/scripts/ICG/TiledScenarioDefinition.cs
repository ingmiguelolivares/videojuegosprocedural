using System;

[Serializable]
public class TiledScenarioCollection
{
    public TiledScenarioDefinition[] scenarios;
}

[Serializable]
public class TiledScenarioDefinition
{
    public string id;
    public string displayName;
    public int seed;
    public int mapWidth;
    public int mapHeight;
    public float houseChance;
    public bool useSandGround;
    public float sandRockChance;
    public float brickWallChance;
    public int maxBrickWallHeight;
    public int minBrickWallSpacing;
}
