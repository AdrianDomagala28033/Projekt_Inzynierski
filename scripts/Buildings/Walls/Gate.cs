using Godot;

public partial class Gate : Building
{
    private AnimatedSprite2D _sprite;
    private Area2D _playerDetector;
    private int _playersInRange = 0;

    public override void _Ready()
    {
        base._Ready();

        _sprite = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
        _playerDetector = GetNodeOrNull<Area2D>("PlayerDetector");

        if (_playerDetector != null)
        {
            _playerDetector.BodyEntered += OnPlayerEntered;
            _playerDetector.BodyExited += OnPlayerExited;
        }

        if (_sprite != null)
        {
            _sprite.Play("closed");
        }
    }

    private void OnPlayerEntered(Node2D body)
    {
        if (!Multiplayer.IsServer()) return;
        if (body is Player)
        {
            _playersInRange++;
            if (_playersInRange == 1)
            {
                Rpc(MethodName.SetGateOpen, true);
            }
        }
    }

    private void OnPlayerExited(Node2D body)
    {
        if (!Multiplayer.IsServer()) return;
        if (body is Player)
        {
            _playersInRange = Mathf.Max(0, _playersInRange - 1);
            if (_playersInRange == 0)
            {
                Rpc(MethodName.SetGateOpen, false);
            }
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
    private void SetGateOpen(bool open)
    {
        if (_sprite == null) return;

        if (open)
        {
            _sprite.Play("open");
        }
        else
        {
            _sprite.PlayBackwards("open");
        }
    }
}