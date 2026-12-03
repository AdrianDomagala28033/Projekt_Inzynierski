using Godot;
using System;

public partial class WinterGenerator : WorldMap
{
    public WinterGenerator() { }

    public override TileSpec GetFlatGroundTile(int x, int y, float detailValue)
    {
        return new TileSpec(0, new Vector2I(5, 4), Tiles.snow);
    }

    public override void GenerateResourceAt(
        WorldMap world,
        int x,
        int y,
        float clusterValue,
        Random rng,
        bool[,] occupied,
        Node container)
    {
        // Skupiska ośnieżonych choinek / sosen
        if (clusterValue > 0.25f)
        {
            if (rng.Next(1, 101) <= 55)
                world.TrySpawnResource(world.winterTrees, x, y, 2, rng, occupied, container);

            return;
        }

        // Skupiska zamarzniętych skał / zasp
        if (clusterValue < -0.45f)
        {
            if (rng.Next(1, 101) <= 25)
                world.TrySpawnResource(world.winterRocks, x, y, 2, rng, occupied, container);
        }
    }
}