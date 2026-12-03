using Godot;
using System;

public partial class DesertGenerator : WorldMap
{
    public DesertGenerator() { }

    public override TileSpec GetFlatGroundTile(int x, int y, float detailValue)
    {
        // Płaskie warianty piasku z paczki Desert (SourceId = 6)
        return new TileSpec(6, new Vector2I(x % 2, y % 2), Tiles.sand);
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
        // Małe skupiska kaktusów / skał pustynnych
        if (clusterValue > 0.50f)
        {
            if (rng.Next(1, 101) <= 15)
                world.TrySpawnResource(world.desertResources, x, y, 2, rng, occupied, container);

            return;
        }

        // Pojedyncze rzadkie obiekty na otwartej pustyni
        if (rng.Next(1, 101) <= 3)
            world.TrySpawnResource(world.desertResources, x, y, 2, rng, occupied, container);
    }
}