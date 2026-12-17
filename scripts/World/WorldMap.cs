using Godot;
using System;
using System.Collections.Generic;

public enum Tiles
{
	grass = 0,
	water = 1,
	sand = 2,
	road = 3,
	cliff = 4,
	ground = 5,
	snow = 6,
	volcanic = 7,
	mushroom = 8
}

public enum BiomeType
{
	Forest,
	Desert,
	Winter,
	Volcanic,
	Mushroom
}

public struct TileSpec
{
	public int SourceId;
	public Vector2I AtlasCoords;
	public Tiles LogicalTile;

	public TileSpec(int sourceId, Vector2I atlasCoords, Tiles logicalTile)
	{
		SourceId = sourceId;
		AtlasCoords = atlasCoords;
		LogicalTile = logicalTile;
	}
}

public partial class WorldMap : Node2D
{
	[ExportGroup("Map Dimensions")]
	[Export] public int worldWidth = 200;
	[Export] public int worldHeight = 200;
	[Export] public int waterBorderSize = 8;

	[ExportGroup("Scene References")]
	[Export] public TileMapLayer groundLayer;
	[Export] public TileMapLayer resourcesLayer;
	//[Export] public Camera2D camera;
	[Export] public PackedScene playerScene;

	[ExportGroup("Noise Settings")]
	[Export] public float biomeFrequency = 0.005f;
	[Export] public float borderFrequency = 0.015f;
	[Export] public float detailFrequency = 0.07f;
	[Export] public float clusterFrequency = 0.02f;
	[Export] public int minBiomeTiles = 600;

	[ExportGroup("Water Tile (TileSet)")]
	[Export] public int waterSourceId = 5;
	[Export] public Vector2I waterAtlasCoords = new Vector2I(1, 1);

	[ExportGroup("Biome Resources (Prefabs)")]
	[Export] public PackedScene[] forestTrees;
	[Export] public PackedScene[] forestRocks;
	[Export] public PackedScene[] desertRocks;
	[Export] public PackedScene[] desertResources;
	[Export] public PackedScene[] winterTrees;
	[Export] public PackedScene[] winterResources;
	[Export] public PackedScene[] volcanicResources;
	[Export] public PackedScene[] mushroomTrees;
	[Export] public PackedScene[] mushroomResources;

	[ExportGroup("Preview Mode")]
	[Export] public bool isPreviewMode = false;

	protected Tiles[,] worldMap;
	protected BiomeType[,] biomeMap;
	protected float[,] detailMap;

	private FastNoiseLite temperatureNoise;
	private FastNoiseLite humidityNoise;
	private FastNoiseLite borderNoise;
	private FastNoiseLite detailNoise;
	private FastNoiseLite clusterNoise;
	private Random rng;
	private AiGridManager _gridManager;

	public WorldMap() { }

	public override void _Ready()
	{
		int globalSeed;
		if (isPreviewMode)
		{
			globalSeed = (int)GD.Randi();
		}
		else
		{
			var connectionManager = GetNode<ConnectionManager>("/root/ConnectionManager");
			globalSeed = connectionManager.GlobalMapSeed;
		}

		InitNoise(globalSeed);

		worldMap = new Tiles[worldWidth, worldHeight];
		biomeMap = new BiomeType[worldWidth, worldHeight];
		detailMap = new float[worldWidth, worldHeight];

		var generators = CreateBiomeGenerators();

		GenerateBiomeGrid();
		RemoveSmallBiomePatches(minBiomeTiles);
		RemoveSmallBiomePatches(minBiomeTiles);
		DrawFlatGround(generators);

		if (isPreviewMode || Multiplayer.MultiplayerPeer != null && Multiplayer.IsServer())
		{
			GenerateResources(generators);
		}

		foreach (var gen in generators.Values)
		{
			gen.Free();
		}
	}

	private void InitNoise(int seed)
	{
		rng = new Random(seed);

		temperatureNoise = CreateNoise(seed, biomeFrequency);
		humidityNoise = CreateNoise(seed + 101, biomeFrequency);
		borderNoise = CreateNoise(seed + 202, borderFrequency);
		detailNoise = CreateNoise(seed + 303, detailFrequency);
		clusterNoise = CreateNoise(rng.Next(), clusterFrequency);
	}

	private FastNoiseLite CreateNoise(int seed, float frequency)
	{
		var noise = new FastNoiseLite();
		noise.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;
		noise.Seed = seed;
		noise.Frequency = frequency;
		return noise;
	}

	private Dictionary<BiomeType, WorldMap> CreateBiomeGenerators()
	{
		return new Dictionary<BiomeType, WorldMap>
		{
			{ BiomeType.Forest, new ForestGenerator() },
			{ BiomeType.Desert, new DesertGenerator() },
			{ BiomeType.Winter, new WinterGenerator() },
			{ BiomeType.Volcanic, new VolcanicGenerator() },
			{ BiomeType.Mushroom, new MushroomGenerator() }
		};
	}

	private void GenerateBiomeGrid()
	{
		for (int x = 0; x < worldWidth; x++)
		{
			for (int y = 0; y < worldHeight; y++)
			{
				float jitterT = borderNoise.GetNoise2D(x, y) * 0.03f;
				float jitterH = borderNoise.GetNoise2D(x + 500, y + 500) * 0.03f;

				float temp = temperatureNoise.GetNoise2D(x, y) + jitterT;
				float humid = humidityNoise.GetNoise2D(x, y) + jitterH;

				biomeMap[x, y] = PickBiome(temp, humid);
				detailMap[x, y] = detailNoise.GetNoise2D(x, y);
			}
		}
	}

	private BiomeType PickBiome(float temp, float humid)
	{
		if (temp < -0.24f)
			return humid < 0.0f ? BiomeType.Winter : BiomeType.Mushroom;

		if (temp > 0.24f)
			return humid < 0.0f ? BiomeType.Desert : BiomeType.Volcanic;

		return BiomeType.Forest;
	}

	private void RemoveSmallBiomePatches(int minTiles)
	{
		bool[,] visited = new bool[worldWidth, worldHeight];
		Vector2I[] dirs =
		{
			new Vector2I(1, 0),
			new Vector2I(-1, 0),
			new Vector2I(0, 1),
			new Vector2I(0, -1)
		};

		for (int x = 0; x < worldWidth; x++)
		{
			for (int y = 0; y < worldHeight; y++)
			{
				if (visited[x, y])
					continue;

				BiomeType currentBiome = biomeMap[x, y];
				var component = new List<Vector2I>();
				var queue = new Queue<Vector2I>();
				var neighborCounts = new Dictionary<BiomeType, int>();

				visited[x, y] = true;
				queue.Enqueue(new Vector2I(x, y));

				while (queue.Count > 0)
				{
					Vector2I pos = queue.Dequeue();
					component.Add(pos);

					foreach (var dir in dirs)
					{
						int nx = pos.X + dir.X;
						int ny = pos.Y + dir.Y;

						if (nx < 0 || nx >= worldWidth || ny < 0 || ny >= worldHeight)
							continue;

						BiomeType neighborBiome = biomeMap[nx, ny];
						if (neighborBiome == currentBiome)
						{
							if (!visited[nx, ny])
							{
								visited[nx, ny] = true;
								queue.Enqueue(new Vector2I(nx, ny));
							}
						}
						else
						{
							neighborCounts.TryGetValue(neighborBiome, out int count);
							neighborCounts[neighborBiome] = count + 1;
						}
					}
				}

				if (component.Count < minTiles && neighborCounts.Count > 0)
				{
					BiomeType dominantNeighbor = currentBiome;
					int maxCount = -1;

					foreach (var kvp in neighborCounts)
					{
						if (kvp.Value > maxCount)
						{
							maxCount = kvp.Value;
							dominantNeighbor = kvp.Key;
						}
					}

					foreach (var cell in component)
					{
						biomeMap[cell.X, cell.Y] = dominantNeighbor;
					}
				}
			}
		}
	}

	private void DrawFlatGround(Dictionary<BiomeType, WorldMap> generators)
	{
		groundLayer.Clear();

		for (int x = 0; x < worldWidth; x++)
		{
			for (int y = 0; y < worldHeight; y++)
			{
				Vector2I pos = new Vector2I(x, y);

				if (IsWaterBorder(x, y))
				{
					worldMap[x, y] = Tiles.water;
					groundLayer.SetCell(pos, waterSourceId, waterAtlasCoords);
					continue;
				}

				BiomeType biome = biomeMap[x, y];
				TileSpec tile = generators[biome].GetFlatGroundTile(x, y, detailMap[x, y]);

				worldMap[x, y] = tile.LogicalTile;
				groundLayer.SetCell(pos, tile.SourceId, tile.AtlasCoords);
			}
		}
	}

	private bool IsWaterBorder(int x, int y)
	{
		return x < waterBorderSize ||
			   x >= worldWidth - waterBorderSize ||
			   y < waterBorderSize ||
			   y >= worldHeight - waterBorderSize;
	}

	private void GenerateResources(Dictionary<BiomeType, WorldMap> generators)
	{
		bool[,] occupied = new bool[worldWidth, worldHeight];

		_gridManager = GetTree().GetFirstNodeInGroup("GridManager") as AiGridManager;
		if (_gridManager != null && !_gridManager.IsInitialized)
			_gridManager.Initialize(this);

		Node resourcesContainer = GetNode("ResourcesManager/ResourcesContainer");
		int centerX = worldWidth / 2;
		int centerY = worldHeight / 2;

		for (int x = 0; x < worldWidth; x++)
		{
			for (int y = 0; y < worldHeight; y++)
			{
				if (worldMap[x, y] == Tiles.water || occupied[x, y])
					continue;

				// Czysta polana na środku mapy pod Totem i spawn graczy
				if (Mathf.Abs(x - centerX) <= 7 && Mathf.Abs(y - centerY) <= 7)
					continue;

				BiomeType biome = biomeMap[x, y];
				float clusterValue = clusterNoise.GetNoise2D(x, y);

				generators[biome].GenerateResourceAt(
					this,
					x,
					y,
					clusterValue,
					rng,
					occupied,
					resourcesContainer
				);
			}
		}
	}
	public bool TrySpawnResource(
		PackedScene[] pool,
		int x,
		int y,
		int footprintSize,
		Random rng,
		bool[,] occupied,
		Node container)
	{
		if (pool == null || pool.Length == 0)
			return false;

		for (int i = x; i < x + footprintSize; i++)
		{
			for (int j = y; j < y + footprintSize; j++)
			{
				if (i < 0 || i >= worldWidth || j < 0 || j >= worldHeight)
					return false;

				if (worldMap[i, j] == Tiles.water || occupied[i, j])
					return false;
			}
		}

		PackedScene prefab = pool[rng.Next(0, pool.Length)];
		if (prefab == null)
			return false;

		var instance = prefab.Instantiate<Node2D>();
		instance.Position = resourcesLayer.MapToLocal(new Vector2I(x, y));
		if (isPreviewMode)
		{
			var sync = instance.GetNodeOrNull("MultiplayerSynchronizer");
			sync?.Free();
		}
		container.AddChild(instance, forceReadableName: true);

		for (int i = x; i < x + footprintSize; i++)
		{
			for (int j = y; j < y + footprintSize; j++)
			{
				occupied[i, j] = true;
				_gridManager?.BlockCell(new Vector2I(i, j));
			}
		}

		return true;
	}

	public virtual TileSpec GetFlatGroundTile(int x, int y, float detailValue)
	{
		return new TileSpec(waterSourceId, waterAtlasCoords, Tiles.water);
	}

	public virtual void GenerateResourceAt(
		WorldMap world,
		int x,
		int y,
		float clusterValue,
		Random rng,
		bool[,] occupied,
		Node container)
	{
	}

	public Tiles GetTile(int x, int y)
	{
		if (x >= 0 && x < worldWidth && y >= 0 && y < worldHeight)
			return worldMap[x, y];

		return Tiles.water;
	}

	public BiomeType GetBiome(int x, int y)
	{
		if (x >= 0 && x < worldWidth && y >= 0 && y < worldHeight)
			return biomeMap[x, y];

		return BiomeType.Forest;
	}
}
