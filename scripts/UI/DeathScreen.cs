using Godot;
using System;

public partial class DeathScreen : Control
{
    [Export] public Label respawnCounter;
    private float remainingTime = 0f;

    public override void _Ready()
    {
        Visible = false;
    }
    public override void _Process(double delta)
    {
        if(!Visible || remainingTime <= 0f) return;
        remainingTime -= (float)delta;
        respawnCounter.Text = $"Time to respawn: {Mathf.CeilToInt(remainingTime)}s";
    }
    public void Initialize(Player player)
    {
        Visible = false;
        player.OnDeathStarted += HandlePlayerDeath;
        player.OnRespawned += HandlePlayerRespawn;
    }

    private void HandlePlayerDeath()
    {
        Visible = true;

        var gameManager = GetTree().GetFirstNodeInGroup("GameManager") as GameManager;
        if(gameManager != null && gameManager.IsTotemDestroyed)
        {
            remainingTime = 0f;
            respawnCounter.Text = "Totem destroyed - waiting for allies";
            return;
        }

        remainingTime = Player.localPlayer.respawnDelay;
    }
    
    private void HandlePlayerRespawn()
    {
        Visible = false;
        remainingTime = 0f;
    }
}
