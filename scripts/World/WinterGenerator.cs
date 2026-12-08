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
		// 1. Gęste zagajniki choinek (sporadyczne zwarte grupy, footprint = 1 pozwala koronami nachodzić na siebie)
		if (clusterValue > 0.40f)
		{
			if (rng.Next(1, 101) <= 75)
				world.TrySpawnResource(world.winterTrees, x, y, 1, rng, occupied, container);

			return;
		}

		// 2. Rozproszone choinki na otwartym śniegu (6% szansy, footprint = 2 trzyma lekki dystans między nimi)
		if (rng.Next(1, 101) <= 6)
		{
			world.TrySpawnResource(world.winterTrees, x, y, 2, rng, occupied, container);
			return;
		}

		// 3. Laski i prezenty losowo rozrzucone po śniegu (2% szansy + małe grupki po 2–3 sztuki)
		if (rng.Next(1, 101) <= 2)
		{
			bool spawned = world.TrySpawnResource(world.winterResources, x, y, 1, rng, occupied, container);

			if (spawned && rng.Next(1, 101) <= 45)
			{
				int extraCount = rng.Next(1, 3);
				for (int i = 0; i < extraCount; i++)
				{
					int nx = x + rng.Next(-2, 3);
					int ny = y + rng.Next(-2, 3);

					if (world.GetBiome(nx, ny) == BiomeType.Winter)
						world.TrySpawnResource(world.winterResources, nx, ny, 1, rng, occupied, container);
				}
			}
		}
	}
}
