using Godot;
using System;

public partial class MenuCameraPan : Camera2D
{
    [Export] public NodePath WorldMapPath = "../Node2D";
    [Export] public float DriftSpeed = 0.04f;
    [Export] public float BaseZoom = 1.6f;

    private Vector2 mapCenter;
    private Vector2 driftRange;
    private float t;
    private float phaseX;
    private float phaseY;

    public override void _Ready()
    {
        Enabled = true;
        MakeCurrent();

        var map = GetNodeOrNull<WorldMap>(WorldMapPath);
        if(map != null && map.groundLayer != null)
        {
            Vector2 topLeft = map.groundLayer.MapToLocal(Vector2I.Zero);
            Vector2 bottomRight = map.groundLayer.MapToLocal(new Vector2I(map.worldWidth - 1, map.worldHeight - 1));
            mapCenter = (topLeft + bottomRight) * 0.5f;
            driftRange = (bottomRight - topLeft) * 0.28f;
        }
        else
        {
            mapCenter = new Vector2(1600, 1600);
            driftRange = new Vector2(800, 800);
        }
        phaseX = (float)GD.RandRange(0, Mathf.Tau);
        phaseY = (float)GD.RandRange(0, Mathf.Tau);
        Zoom = new Vector2(BaseZoom, BaseZoom);
		UpdateCameraTransform();
    }
    public override void _Process(double delta)
	{
		t += DriftSpeed * (float)delta;
		UpdateCameraTransform();
	}
    private void UpdateCameraTransform()
    {
        float offsetX = Mathf.Sin(t + phaseX) * driftRange.X;
        float offsetY = Mathf.Sin(t * 0.73f + phaseY) * driftRange.Y;
        Position = mapCenter + new Vector2(offsetX, offsetY);

        float z = BaseZoom + Mathf.Sin(t * 0.4f) * 0.12f;
        Zoom = new Vector2(z, z);
    }


}
