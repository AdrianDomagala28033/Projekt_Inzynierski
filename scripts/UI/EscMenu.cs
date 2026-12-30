using Godot;
using System;

public partial class EscMenu : PanelContainer
{
    [Export] TextureButton saveButton;
    [Export] TextureButton optionsButton;
    [Export] TextureButton leaveButton;
    public ConnectionManager connectionManager;
    public event Action OnLeavePressed;

    public override void _Ready()
    {
        connectionManager = GetNode<ConnectionManager>("/root/ConnectionManager");
        this.Visible = false;
        ProcessMode = Node.ProcessModeEnum.Always;
    }
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("esc_menu") && !@event.IsEcho())
        {
            Visible = !Visible;
            GetTree().Paused = Visible;
            GetTree().Root.SetInputAsHandled();
        }
    }
    public void OnLeaveButtonPressed()
    {
        GetTree().Paused = false;
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.IsServer())
            connectionManager.Rpc(nameof(ConnectionManager.ForceDisconnectClientRpc));
        else
            connectionManager.RpcId(1, nameof(ConnectionManager.ClientLeavingLobbyRpc));

        var signaling = GetNodeOrNull<Signaling>("/root/Signaling");
        signaling?.EndConnection();

        var connManager = GetNodeOrNull<ConnectionManager>("/root/ConnectionManager");
        connManager?.ClearNetworkState();

        
        var gameManager = GetTree().GetFirstNodeInGroup("GameManager") as GameManager;
        gameManager?.ResetGameState();

        if (connManager != null)
            connManager.ChangeScene("res://scenes/menu/MenuController.tscn");
        else
            GetTree().ChangeSceneToFile("res://scenes/menu/MenuController.tscn");


    }

}
