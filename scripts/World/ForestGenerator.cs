using Godot;
using System;

public partial class ForestGenerator : WorldMap
{
    public ForestGenerator() { }

    public override TileSpec GetFlatGroundTile(int x, int y, float detailValue)
    {
        // Deterministyczny rzut 0..99 dla każdego pola (identyczny u wszystkich graczy)
        uint hash = (uint)(x * 374761393 + y * 668265263);
        hash = (hash ^ (hash >> 13)) * 1274126177;
        int roll = (int)((hash ^ (hash >> 16)) % 100);

        // ID = 9 (Grass_Tiles_3.png) — łącznie 15% kępek trawy
        if (roll < 5)
            return new TileSpec(9, new Vector2I(5, 9), Tiles.grass); // kępki trawy 1
        if (roll < 10)
            return new TileSpec(9, new Vector2I(6, 9), Tiles.grass); // kępka trawy 2
        if (roll < 15)
            return new TileSpec(9, new Vector2I(7, 9), Tiles.grass); // kępki trawy 3

        return new TileSpec(7, new Vector2I(0, 0), Tiles.grass);     // bazowa trawa (85%)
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
        // Gęste zagajniki drzew w miejscach o wysokim szumie (jak w oryginalnym skrypcie)
        if (clusterValue > 0.2f)
        {
            if (rng.Next(1, 101) <= 70)
                world.TrySpawnResource(world.forestTrees, x, y, 2, rng, occupied, container);

            return;
        }

        // Skupiska skał na polanach
        if (clusterValue < -0.45f)
        {
            if (rng.Next(1, 101) <= 30)
                world.TrySpawnResource(world.forestRocks, x, y, 2, rng, occupied, container);
        }
    }
}