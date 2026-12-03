using Godot;
using System;

public partial class MushroomGenerator : WorldMap
{
    public MushroomGenerator() { }

    public override TileSpec GetFlatGroundTile(int x, int y, float detailValue)
    {
        // Deterministyczny rzut 0..99 dla każdego pola (identyczny u wszystkich graczy)
        uint hash = (uint)(x * 374761393 + y * 668265263);
        hash = (hash ^ (hash >> 13)) * 1274126177;
        int roll = (int)((hash ^ (hash >> 16)) % 100);

        if (roll < 18)
            return new TileSpec(8, new Vector2I(3, 2), Tiles.mushroom);  // pęknięcia 1
        if (roll < 36)
            return new TileSpec(8, new Vector2I(4, 2), Tiles.mushroom);  // pęknięcia 2
        if (roll < 53)
            return new TileSpec(8, new Vector2I(3, 3), Tiles.mushroom); // pęknięcia 3
        if (roll < 70)
            return new TileSpec(8, new Vector2I(4, 3), Tiles.mushroom); // pęknięcia 4

        return new TileSpec(8, new Vector2I(3, 4), Tiles.mushroom);     // gładka baza (30%)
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
        // Gęste skupiska grzybów
        if (clusterValue > 0.15f)
        {
            if (rng.Next(1, 101) <= 65)
                world.TrySpawnResource(world.mushroomResources, x, y, 2, rng, occupied, container);

            return;
        }

        // Rzadsze grzyby na pozostałym obszarze biomu
        if (rng.Next(1, 101) <= 12)
            world.TrySpawnResource(world.mushroomResources, x, y, 2, rng, occupied, container);
    }
}