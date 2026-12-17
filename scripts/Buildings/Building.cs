using Godot;
using Godot.Collections;

public partial class Building : StaticBody2D, IDamageable
{
    [ExportGroup("Building Stats")]
    [Export] public int MaxHealth = 100;

    [ExportGroup("Building Cost")]
    [Export] public Array<MaterialCost> buildingCosts = new Array<MaterialCost>();

    [ExportGroup("Grid Settings")]
    [Export] public Vector2[] OccupiedTilesOffsets = new Vector2[] { new Vector2(0, 0) };
    
    public int CurrentHealth { get; protected set; }
    public Dictionary<MaterialType, int> requiredMaterials = new Dictionary<MaterialType, int>();
    
    public AiGridManager GridManager; 
    private const int PenaltyMultiplier = 50;

    public override void _Ready()
    {
        CurrentHealth = MaxHealth;
        AddToGroup("buildings");

        GD.Print($"[{Name}] Inspektor przekazał tablicę o rozmiarze: {OccupiedTilesOffsets.Length}");

        CallDeferred(MethodName.InitBuildingGridDeferred);
    }

    private void InitBuildingGridDeferred()
    {
        if (IsQueuedForDeletion()) return;

        if (GridManager == null)
        {
            GridManager = GetTree().GetFirstNodeInGroup("GridManager") as AiGridManager;
        }

        if (GridManager != null)
        {
            if (GridManager.IsInitialized)
            {
                UpdateGridPenalties(Mathf.Max(0, CurrentHealth) * PenaltyMultiplier);
            }
            else
            {
                GridManager.GridInitialized += OnBuildingGridInitialized;
            }
        }
    }

    private void OnBuildingGridInitialized()
    {
        if (GridManager != null)
        {
            GridManager.GridInitialized -= OnBuildingGridInitialized;
            UpdateGridPenalties(Mathf.Max(0, CurrentHealth) * PenaltyMultiplier);
        }
    }

    public override void _ExitTree()
    {
        if (GridManager != null)
        {
            GridManager.GridInitialized -= OnBuildingGridInitialized;
            UpdateGridPenalties(0);
        }
    }

    public virtual void TakeDamage(int amount, Node2D attacker = null)
    {
        if (!Multiplayer.IsServer()) return;
        CurrentHealth -= amount;
        GD.Print($"[{Name}] Otrzymał {amount} obrażeń. Zostało: {CurrentHealth}/{MaxHealth} HP.");

        if (GridManager != null)
        {
            UpdateGridPenalties(Mathf.Max(0, CurrentHealth) * PenaltyMultiplier);
        }

        if (CurrentHealth <= 0)
        {
            Die();
            if (IsInGroup("Totem"))
            {
                var gameManager = GetTree().GetFirstNodeInGroup("GameManager") as GameManager;
                gameManager.NotifyTotemDestroyed();
            }
        }
    }

    protected virtual void Die()
    {
        if (!Multiplayer.IsServer()) return;
        GD.Print($"[{Name}] Zniszczony!");
        
        if (GridManager != null)
        {
            UpdateGridPenalties(0);
        }

        QueueFree();
    }

    public void UpdateGridPenalties(int penaltyValue)
    {
        if (GridManager == null || !GridManager.IsInitialized) return;

        Vector2I baseGridPos = new Vector2I(
            Mathf.FloorToInt(GlobalPosition.X / 16.0f), 
            Mathf.FloorToInt(GlobalPosition.Y / 16.0f)
        );

        foreach (Vector2 offset in OccupiedTilesOffsets)
        {
            Vector2I targetTile = baseGridPos + new Vector2I(Mathf.RoundToInt(offset.X), Mathf.RoundToInt(offset.Y));
            GridManager.SetObstaclePenalty(targetTile, penaltyValue);
        }
    }
    
    public void InitializeCost()
    {
        requiredMaterials.Clear();
        if (buildingCosts != null)
        {
            foreach (var cost in buildingCosts)
            {
                if (cost != null)
                    requiredMaterials[cost.material] = cost.amount;
            }
        }
    }
}