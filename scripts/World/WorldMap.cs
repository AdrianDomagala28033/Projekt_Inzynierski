using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static Godot.FastNoiseLite;

public enum Tiles
{
    grass = 0,
    water = 1,
    sand = 2,
    road = 3,
    cliff = 4,
    ground = 5
}

public partial class WorldMap : Node2D
{
    [Export] public int worldWidth;
    [Export] public int worldHeight;
    [Export] public int brushSize = 5;
    [Export] public TileMapLayer groundLayer;
    [Export] public TileMapLayer resourcesLayer;
    [Export] public Camera2D camera;
    [Export] public PackedScene playerScene;

	[Export] public PackedScene[] trees;
	[Export] public PackedScene[] rocks;

    private Tiles[,] worldMap;
    private FastNoiseLite noise;
    private Random rng;

    public override void _Ready()
    {
        var connectionManager = GetNode<ConnectionManager>("/root/ConnectionManager");
        int globalSeed = connectionManager.GlobalMapSeed;
        noise = new FastNoiseLite();
        rng = new Random(globalSeed);
        noise.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;
        noise.Seed = globalSeed;
        noise.Frequency = 0.05f;

		worldMap = new Tiles[worldWidth, worldHeight];
		CleanMap();
		GeneratePath((worldHeight*worldWidth)/2, new Vector2I((int)worldWidth/2, (int)worldHeight/2));
		SmoothMap();
		GenerateBeach();
		if(Multiplayer.IsServer())
			GenerateResources();
		DrawGround();

	}
	

    private void DrawGround()
    {
		int waterAtlasId = 5;
		int sandAtlasId = 6;
		int grassAtlasId = 7;
        for (int x = 0; x < worldWidth; x++)
        {
            for (int y = 0; y < worldHeight; y++)
            {
                if(worldMap[x, y] == Tiles.grass)
					groundLayer.SetCell(new Vector2I(x, y), grassAtlasId, new Vector2I(0, 0));
                else if(worldMap[x, y] == Tiles.water)
					groundLayer.SetCell(new Vector2I(x, y), waterAtlasId, new Vector2I(1, 1));
                else if(worldMap[x, y] == Tiles.sand)
				{
					int offsetX = x % 2;
                    int offsetY = y % 2;
                    groundLayer.SetCell(new Vector2I(x, y), sandAtlasId, new Vector2I(offsetX, offsetY));
				}
            }
        }
    }

    private void GeneratePath(int maxSteps, Vector2I position)
    {
        Vector2I direction = new Vector2I(0,1);
        Vector2I[] directions = {new Vector2I(1,0), new Vector2I(-1,0), new Vector2I(0,1), new Vector2I(0, -1)};
        for (int i = 0; i < maxSteps; i++)
        {
            for (int x = position.X-brushSize; x <= position.X+brushSize; x++)
            {
                for (int y = position.Y-brushSize; y <= position.Y+brushSize; y++)
                {
                    int dx = x - position.X;
                    int dy = y - position.Y;
                    if(x < worldWidth && x >= 0 && y < worldHeight && y >= 0)
                        if((dx*dx) + (dy*dy) <= (brushSize*brushSize))
                            worldMap[x, y] = 0;
                }
            }
            float decision = rng.Next(0, 101);
            if(decision <= 25)
                direction = directions[rng.Next(0, directions.Length)];
            if ((position + direction).X < worldWidth && (position + direction).Y < worldHeight && (position + direction).X >= 0 && (position + direction).Y >= 0)
                position += direction;
            else
                direction = directions[rng.Next(0, directions.Length)];
        }
    }

	public void CleanMap()
	{
		for (int x = 0; x < worldWidth; x++)
		{
			for (int y = 0; y < worldHeight; y++)
			{
				worldMap[x, y] = Tiles.water;

			}
		}
	}
	public void SmoothMap()
	{
		Tiles[,] tempMap = (Tiles[,])worldMap.Clone();
		for (int x = 1; x < worldWidth - 1; x++)
		{
			for(int y = 1; y < worldHeight - 1; y++)
			{
				int blocksAround = 0;
				for (int i = x - 1; i <= x+1; i++)
				{
					for (int j = y-1; j <= y+1; j++)
					{
						if(tempMap[i,j] == Tiles.grass)
							blocksAround++;
					}
				}
				if(tempMap[x, y] == Tiles.water && blocksAround >= 3)
					worldMap[x,y] = Tiles.grass;
				if(tempMap[x, y] == Tiles.grass && blocksAround <3)
					worldMap[x,y] = Tiles.water;
			}
		}
	}
	private void GenerateBeach()
	{
		Tiles[,] tempMap = (Tiles[,])worldMap.Clone();
		int beachBrushSize = 3;
		for (int x = 1; x < worldWidth - 1; x++)
		{
			for(int y = 1; y < worldHeight - 1; y++)
			{
				if (tempMap[x,y] == Tiles.grass && (tempMap[x-1,y] == Tiles.water || tempMap[x+1,y] == Tiles.water || tempMap[x,y-1] == Tiles.water || tempMap[x,y+1] == Tiles.water))
				{
					for (int i = -beachBrushSize; i <= beachBrushSize; i++)
					{
						for (int j = -beachBrushSize; j <= beachBrushSize; j++)
						{
							int dx = x + i;
							int dy = y + j;
							if(dx < worldWidth && dx >= 0 && dy < worldHeight && dy >= 0)
								if((i*i) + (j*j) <= (beachBrushSize*beachBrushSize))
									if(tempMap[dx,dy] == Tiles.grass)
										worldMap[dx, dy] = Tiles.sand;
						}
						
					}
				}
			}
		}
	}
	private void GenerateResources()
	{
		bool[,] occupied = new bool[worldWidth, worldHeight];

		var gridManager = GetTree().GetFirstNodeInGroup("GridManager") as AiGridManager;
		if(gridManager != null && !gridManager.IsInitialized)
			gridManager.Initialize(this);

		FastNoiseLite biomeNoise = new FastNoiseLite();
		biomeNoise.NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth;
		biomeNoise.Frequency = 0.02f;
		biomeNoise.Seed = rng.Next();
		for (int x = 0; x < worldWidth; x++)
		{
			for (int y = 0; y < worldHeight; y++)
			{
				if(worldMap[x,y] == Tiles.water)
					continue;
				if(worldMap[x,y] == Tiles.grass)
				{
					float value = biomeNoise.GetNoise2D(x, y);
					if(value > 0.2f)
					{
						int chance = rng.Next(1, 100);
						if (chance <= 70)
						{
							if (!occupied[x, y])
							{
								var instance = trees[0].Instantiate<Node2D>();
								instance.Position = resourcesLayer.MapToLocal(new Vector2I(x, y));
								GetNode("ResourcesManager/ResourcesContainer").AddChild(instance, forceReadableName: true);
								for (int i = x; i <= x+1; i++)
									for (int j = y; j <= y+1; j++)
										if(i < worldWidth && j < worldHeight)
										{
											occupied[i,j] = true;
											gridManager?.BlockCell(new Vector2I(i, j));
										}
							}
							
						}
					}
					if(value < -0.45f)
					{
						int chance = rng.Next(1, 100);
						if (chance <= 30)
						{
							if (!occupied[x, y])
							{
								var instance = rocks[rng.Next(0, rocks.Length)].Instantiate<Node2D>();
								instance.Position = resourcesLayer.MapToLocal(new Vector2I(x, y));
								GetNode("ResourcesManager/ResourcesContainer").AddChild(instance, forceReadableName: true);
								for (int i = x; i <= x+1; i++)
									for (int j = y; j <= y+1; j++)
										if(i < worldWidth && j < worldHeight)
										{
											occupied[i,j] = true;
											gridManager?.BlockCell(new Vector2I(i, j));
										}
							}
							
						}
						
					}
				}
			}
		}
	}

        public Tiles GetTile(int x, int y)
		{
			if (x >= 0 && x < worldWidth && y >= 0 && y < worldHeight)
				return worldMap[x, y];
				
			return Tiles.water;
		}
	
	
}