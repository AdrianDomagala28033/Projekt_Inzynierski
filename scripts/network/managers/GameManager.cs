using Godot;
using System;

public partial class GameManager : Node
{
    public int TotalWood {get; set;}
    public int TotalRock {get; set;}
    public int WaveNumber {get; set;}
    public float WaveCounter {get; set;}
    public bool IsGameInProgress {get; set;}
    public bool IsTotemDestroyed {get; set;}

    public Action<int, int> OnResourcesUpdated;
    public Action OnWaveTimerTicked;
    public Action OnGameOver;

    public override void _Ready()
    {
        AddToGroup("GameManager");
        ResetGameState();
    }
    public void ResetGameState()
    {
        IsGameInProgress = true;
        IsTotemDestroyed = false;
        TotalRock = 0;
        TotalWood = 0;
        WaveNumber = 0;
        WaveCounter = 0;

    }

    public void AddWood(int amountToAdd)
    {
        if(!Multiplayer.IsServer()) return;
        TotalWood += amountToAdd;
        Rpc(nameof(OnResourcesChanged), TotalWood, TotalRock);
    }
    public void AddRock(int quantity)
    {
        if(!Multiplayer.IsServer()) return;
        TotalRock += quantity;
        Rpc(nameof(OnResourcesChanged), TotalWood, TotalRock);
    }
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
    public void OnResourcesChanged(int newTotalWood, int newTotalRock)
    {
        TotalWood = newTotalWood;
        TotalRock = newTotalRock;
        OnResourcesUpdated?.Invoke(TotalWood, TotalRock);
    }
    public void NotifyTotemDestroyed()
    {
        if(!Multiplayer.IsServer() || IsTotemDestroyed) return;
        IsTotemDestroyed = true;
        Rpc(MethodName.SyncTotemDestroyedRpc);
        CheckGameOverCondition();
    }
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
    public void SyncTotemDestroyedRpc()
    {
        IsTotemDestroyed = true;
    }
    public void CheckGameOverCondition()
    {
        if(!Multiplayer.IsServer() || !IsGameInProgress || !IsTotemDestroyed) return;
        var players = GetTree().CurrentScene.GetNodeOrNull("PlayersManager/PlayersContainer");
        if(players == null) return;
        foreach (Node child in players.GetChildren())
        {
            if(child is Player player)
            {
                if(!player.isDead) return;
            }
        }
        IsGameInProgress = false;
        var waveManager = GetTree().GetFirstNodeInGroup("WaveManager") as WaveManager;
        Rpc(MethodName.TriggerGameOverRpc, waveManager.CurrentWave);
        
    }
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
    public void TriggerGameOverRpc(int finalWave)
    {
        WaveNumber = finalWave;
        IsGameInProgress = false;
        OnGameOver?.Invoke();
    }

}
