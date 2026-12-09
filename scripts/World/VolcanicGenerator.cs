using Godot;
using System;

public partial class VolcanicGenerator : WorldMap
{
    public VolcanicGenerator() { }

    public override TileSpec GetFlatGroundTile(int x, int y, float detailValue)
    {
        if (detailValue > 0.30f)
            return new TileSpec(1, new Vector2I(5, 1), Tiles.volcanic); // skała z pęknięciami lawy

        return new TileSpec(1, new Vector2I(2, 1), Tiles.volcanic); // bazowa ciemna skała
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
        // Gęste skupiska skał wulkanicznych / kryształów
        if (clusterValue > 0.30f)
        {
            if (rng.Next(1, 101) <= 40)
                world.TrySpawnResource(world.volcanicResources, x, y, 2, rng, occupied, container);

            return;
        }

        // Pojedyncze głazy na pozostałym obszarze (6%, jak w Twojej wersji)
        if (rng.Next(1, 101) <= 6)
            world.TrySpawnResource(world.volcanicResources, x, y, 2, rng, occupied, container);
    }
}