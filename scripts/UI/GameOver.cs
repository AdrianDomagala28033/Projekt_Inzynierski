using Godot;
using System;

public partial class GameOver : Panel
{
    [Export] public Label WaveLabel;
    [Export] public GridContainer StatsTable;
    [Export] public TextureButton leaveButton;
    private GameManager gameManager;
    private ConnectionManager connectionManager;

    public override void _Ready()
    {
        connectionManager = GetNode<ConnectionManager>("/root/ConnectionManager");
        Visible = false;
        ProcessMode = Node.ProcessModeEnum.Always;
        gameManager = GetTree().GetFirstNodeInGroup("GameManager") as GameManager;
        gameManager.OnGameOver += HandleGameOver;
    }
    public override void _ExitTree()
    {
        if(gameManager != null)
        {
            gameManager.OnGameOver -= HandleGameOver;
        }
    }

    private void HandleGameOver()
    {
        var deathScreen = GetNodeOrNull<DeathScreen>("/root/Main/UIManager/DeathScreen");
        if(deathScreen != null)
            deathScreen.Visible = false;
        if(WaveLabel != null)
        {
            WaveLabel.Text = $"Wave number: {gameManager.WaveNumber}";
        }
        foreach (Node child in StatsTable.GetChildren())
        {
            child.QueueFree();
        }
        
        var nameLabel = new Label();
        var deathCounter = new Label();
        nameLabel.Text = "Player";
        deathCounter.Text = "Deaths";
        StatsTable.AddChild(nameLabel);
        StatsTable.AddChild(deathCounter);

        
        var playersContainer = GetTree().CurrentScene.GetNodeOrNull("PlayersManager/PlayersContainer");
        foreach (Node child in playersContainer.GetChildren())
        {
            if (child is Player player)
            {
                string resolvedName = connectionManager.PlayerList.Find(p => p.Id == int.Parse(player.Name))?.Name ?? player.Name;  
                
                var playerName = new Label();
                var playerDeaths = new Label();
                playerName.Text = resolvedName;
                playerDeaths.Text = player.deathCounter.ToString();
                StatsTable.AddChild(playerName);
                StatsTable.AddChild(playerDeaths);
            }
        }
        Visible = true;
        GetTree().Paused = true;
    }
    public void _on_texture_button_pressed()
    {
        GetTree().Paused = false;
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.IsServer())
            connectionManager.Rpc(nameof(ConnectionManager.ForceDisconnectClientRpc));

        var signaling = GetNodeOrNull<Signaling>("/root/Signaling");
        signaling?.EndConnection();

        var connManager = GetNodeOrNull<ConnectionManager>("/root/ConnectionManager");
        connManager?.ClearNetworkState();
        
        gameManager.ResetGameState();

        if (connManager != null)
            connManager.ChangeScene("res://scenes/menu/MenuController.tscn");
        else
            GetTree().ChangeSceneToFile("res://scenes/menu/MenuController.tscn");

    }

}
