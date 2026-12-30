using Godot;
using System;
using System.Collections.Generic;

public partial class NetworkSetup : CanvasLayer
{
	[Export] public LineEdit LobbyCode;
	public event Action OnCreatePressed;
	public event Action OnJoinPressed;
	public event Action OnLeavePressed;
	public ConnectionManager connectionManager;
	private Signaling signaling;

	public override void _Ready()
	{
		connectionManager = GetNode<ConnectionManager>("/root/ConnectionManager");
		signaling = GetNode<Signaling>("/root/Signaling");

		Multiplayer.ConnectedToServer += OnConnected;
		connectionManager.OnLobbyCreated += OnCreated;
		signaling.OnJoinFailed += HandleJoinFailed;
	}
	public override void _ExitTree()
	{
		Multiplayer.ConnectedToServer -= OnConnected;
		connectionManager.OnLobbyCreated -= OnCreated;
		signaling.OnJoinFailed -= HandleJoinFailed;
	}

	private void HandleJoinFailed()
	{
		GetNode<LoadingScreen>("/root/LoadingScreen").HideLoading();
		LobbyCode.Text = "Invalid code!";
	}

	public void OnCreateButtonPressed()
	{
		GetNode<LoadingScreen>("/root/LoadingScreen").ShowLoading();
		connectionManager.HostGame(GetPlayerName(), GetPlayerAppearance());
	}
	public void OnJoinButtonPressed()
	{
		if(string.IsNullOrEmpty(LobbyCode.Text)) return;
		GetNode<LoadingScreen>("/root/LoadingScreen").ShowLoading();
		connectionManager.JoinGame(LobbyCode.Text, GetPlayerName(), GetPlayerAppearance());

	}
	public void OnLeaveButtonPressed()
	{
		OnLeavePressed?.Invoke();
	}
	private string GetPlayerName()
	{
		using var file = FileAccess.Open("user://profile.json", FileAccess.ModeFlags.Read);
		if(file != null)
		{
			string jsonText = file.GetAsText();
			var parsedData = Json.ParseString(jsonText).AsGodotDictionary();

			return parsedData["PlayerName"].AsString();
		}
		else
			return "Player";
	}
	private string GetPlayerAppearance()
	{
		using var file = FileAccess.Open("user://profile.json", FileAccess.ModeFlags.Read);
		if(file != null)
		{
			string jsonText = file.GetAsText();
			var parsedData = Json.ParseString(jsonText).AsGodotDictionary();

			return Json.Stringify(parsedData["Appearance"]);
		}
		else
			return "{\"Chest\":0,\"Feet\":0,\"Head\":0,\"Legs\":0}";
		
	}
	private void OnConnected()
	{
		GetNode<LoadingScreen>("/root/LoadingScreen").HideLoading();
		OnJoinPressed?.Invoke();
	}
	private void OnCreated(string code)
	{
		if (!IsInstanceValid(this) || IsQueuedForDeletion()) 
		{
			return;
		}
		GetNode<LoadingScreen>("/root/LoadingScreen").HideLoading();
		OnCreatePressed?.Invoke();
	}
}
