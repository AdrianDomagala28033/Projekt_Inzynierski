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
		// 1. Skupiska pustynnych skał (formacje skalne)
		if (clusterValue > 0.26f)
		{
			if (rng.Next(1, 101) <= 45)
				world.TrySpawnResource(world.desertRocks, x, y, 2, rng, occupied, container);

			return;
		}

		// 2. Kaktusy, czaszki i suche krzaki losowo na otwartym piasku (2.5% szansy)
		if (rng.Next(1, 101) <= 25 && rng.Next(1, 11) == 1) // ~2.5% szansy na kafelek
		{
			bool spawned = world.TrySpawnResource(world.desertResources, x, y, 1, rng, occupied, container);

			// Ewentualnie 1 dodatkowy obiekt tuż obok (35% szansy na parę, np. duży + mały kaktus)
			if (spawned && rng.Next(1, 101) <= 35)
			{
				int nx = x + rng.Next(-2, 3);
				int ny = y + rng.Next(-2, 3);

				if (world.GetBiome(nx, ny) == BiomeType.Desert)
					world.TrySpawnResource(world.desertResources, nx, ny, 1, rng, occupied, container);
			}
		}
	}
}
