using Godot;
using System.Collections.Generic;

namespace TankArena.Presentation;

/// <summary>Opaque rounded tiles; open bands communicate pass-through without alpha sorting.</summary>
public sealed class ShotPanelVisual
{
    private readonly StandardMaterial3D _material = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled
    };
    private readonly MeshInstance3D _surface;
    private readonly ArrayMesh _bankMesh, _passMesh;
    private readonly Label3D _frontLabel, _backLabel;
    private readonly Node3D _owner;

    public ShotPanelVisual(Node3D owner, float width)
    {
        _owner = owner;
        _bankMesh = BuildMesh(width, false);
        _passMesh = BuildMesh(width, true);
        _surface = new MeshInstance3D
        {
            Name = "PanelVisual",
            MaterialOverride = _material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        owner.AddChild(_surface);
        _frontLabel = MakeLabel("PhaseLabel", 0.24f, 0);
        _backLabel = MakeLabel("PhaseLabelBack", -0.24f, Mathf.Pi);
        owner.AddChild(_frontLabel);
        owner.AddChild(_backLabel);
    }

    public void SetState(bool reflecting, bool warning, bool compact)
    {
        _surface.Mesh = reflecting ? _bankMesh : _passMesh;
        _material.AlbedoColor = warning ? new Color(1f, 0.79f, 0.35f)
            : reflecting ? new Color(0.32f, 0.9f, 0.8f)
            : new Color(0.76f, 0.65f, 1f);
        string label = warning ? (reflecting ? "PASS SOON" : "BANK SOON")
            : compact ? (reflecting ? "BANK" : "PASS")
            : reflecting ? "BANK SHOTS" : "SHELLS PASS";
        _frontLabel.Text = _backLabel.Text = label;
    }

    public void FaceCamera(Camera3D camera)
    {
        bool front = _owner.ToLocal(camera.GlobalPosition).Z >= 0;
        _frontLabel.Visible = front;
        _backLabel.Visible = !front;
    }

    private static Label3D MakeLabel(string name, float z, float yaw) => new()
    {
        Name = name,
        Position = new Vector3(0, 0, z),
        Rotation = new Vector3(0, yaw, 0),
        FontSize = 42,
        PixelSize = 0.009f,
        Modulate = new Color(0.055f, 0.09f, 0.16f),
        OutlineSize = 0
    };

    private static ArrayMesh BuildMesh(float width, bool open)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        if (open)
        {
            AddTile(mesh, width, 0.36f, -1.32f, 0.17f);
            AddTile(mesh, width, 0.78f, 0, 0.22f);
            AddTile(mesh, width, 0.36f, 1.32f, 0.17f);
        }
        else AddTile(mesh, width, 3f, 0, 0.26f);
        return mesh.Commit();
    }

    // A single closed extrusion per tile, with no intersecting or coplanar decorative faces.
    private static void AddTile(SurfaceTool mesh, float width, float height, float y, float radius)
    {
        var ring = new List<Vector2>();
        Vector2[] centers =
        {
            new(width / 2 - radius, height / 2 - radius),
            new(-width / 2 + radius, height / 2 - radius),
            new(-width / 2 + radius, -height / 2 + radius),
            new(width / 2 - radius, -height / 2 + radius)
        };
        for (int corner = 0; corner < 4; corner++)
            for (int step = 0; step <= 8; step++)
            {
                float angle = (corner * 90 + step * 90f / 8) * Mathf.Pi / 180;
                ring.Add(centers[corner] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }

        Vector3 Point(Vector2 p, float z) => new(p.X, p.Y + y, z);
        void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            mesh.SetNormal(normal);
            mesh.AddVertex(a);
            mesh.AddVertex(b);
            mesh.AddVertex(c);
        }
        for (int i = 0; i < ring.Count; i++)
        {
            Vector2 a = ring[i], b = ring[(i + 1) % ring.Count];
            Triangle(new Vector3(0, y, 0.175f), Point(b, 0.175f), Point(a, 0.175f), Vector3.Back);
            Triangle(new Vector3(0, y, -0.175f), Point(a, -0.175f), Point(b, -0.175f), Vector3.Forward);
            Vector2 edge = b - a;
            Vector3 normal = new Vector3(edge.Y, -edge.X, 0).Normalized();
            Triangle(Point(a, 0.175f), Point(b, 0.175f), Point(b, -0.175f), normal);
            Triangle(Point(a, 0.175f), Point(b, -0.175f), Point(a, -0.175f), normal);
        }
    }
}
