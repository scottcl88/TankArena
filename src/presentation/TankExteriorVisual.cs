using Godot;
using System.Collections.Generic;

namespace TankArena.Presentation;

/// <summary>Shared, original tank exterior. Geometry is presentation only.</summary>
public partial class TankExteriorVisual : Node3D
{
    [Export] public Color IdentityColor { get; set; } = new(0.14f, 0.72f, 0.64f);
    [Export] public bool HideFromOwnCamera { get; set; }

    private readonly List<MeshInstance3D> _parts = new();
    private readonly StandardMaterial3D _bodyMaterial = NewMaterial();
    private readonly StandardMaterial3D _turretMaterial = NewMaterial();
    private readonly StandardMaterial3D _trackMaterial = NewMaterial();
    private readonly StandardMaterial3D _wheelMaterial = NewMaterial();
    private readonly StandardMaterial3D _metalMaterial = NewMaterial();
    private readonly StandardMaterial3D _detailMaterial = NewMaterial();

    public override void _Ready()
    {
        AddPart("Body", BuildPrism(1.08f, 1.55f, 0.9f, 1.34f, 0.28f, 0.14f, 0.71f),
            Vector3.Zero, Vector3.Zero, _bodyMaterial);
        var trackMesh = BuildTrackBelt();
        AddPart("LeftTrack", trackMesh, new Vector3(-1.08f, 0, 0), Vector3.Zero, _trackMaterial);
        AddPart("RightTrack", trackMesh, new Vector3(1.08f, 0, 0), Vector3.Zero, _trackMaterial);
        var wheelMesh = new CylinderMesh { TopRadius = 0.205f, BottomRadius = 0.205f,
            Height = 0.085f, RadialSegments = 12 };
        for (int side = -1; side <= 1; side += 2)
            for (int wheel = 0; wheel < 4; wheel++)
                AddPart($"RoadWheel_{side}_{wheel}", wheelMesh,
                    new Vector3(side * 1.235f, 0.38f, -1.02f + wheel * 0.68f),
                    new Vector3(0, 0, Mathf.Pi / 2), _wheelMaterial);
        AddPart("Turret", BuildPrism(0.67f, 0.83f, 0.51f, 0.68f, 0.19f, 0.66f, 1.1f),
            new Vector3(0, 0, 0.1f), Vector3.Zero, _turretMaterial);
        AddPart("GunCollar", new CylinderMesh { TopRadius = 0.25f, BottomRadius = 0.25f,
                Height = 0.3f, RadialSegments = 12 },
            new Vector3(0, 0.9f, -0.78f), new Vector3(Mathf.Pi / 2, 0, 0), _detailMaterial);
        AddPart("Barrel", new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.18f,
                Height = 1.34f, RadialSegments = 12 },
            new Vector3(0, 0.9f, -1.44f), new Vector3(Mathf.Pi / 2, 0, 0), _metalMaterial);
        AddPart("MuzzleSleeve", new CylinderMesh { TopRadius = 0.2f, BottomRadius = 0.2f,
                Height = 0.17f, RadialSegments = 12 },
            new Vector3(0, 0.9f, -2.06f), new Vector3(Mathf.Pi / 2, 0, 0), _detailMaterial);
        AddPart("Hatch", new CylinderMesh { TopRadius = 0.19f, BottomRadius = 0.21f,
                Height = 0.07f, RadialSegments = 12 },
            new Vector3(0, 1.1f, 0.42f), Vector3.Zero, _detailMaterial);
        SetIdentity(IdentityColor, HideFromOwnCamera);
    }

    public void SetIdentity(Color color, bool hideFromOwnCamera)
    {
        IdentityColor = color;
        HideFromOwnCamera = hideFromOwnCamera;
        _bodyMaterial.AlbedoColor = new Color(0.27f, 0.32f, 0.36f).Lerp(color, 0.43f);
        _turretMaterial.AlbedoColor = color;
        _trackMaterial.AlbedoColor = new Color(0.17f, 0.2f, 0.23f);
        _wheelMaterial.AlbedoColor = new Color(0.31f, 0.35f, 0.39f);
        _metalMaterial.AlbedoColor = new Color(0.31f, 0.35f, 0.39f);
        _detailMaterial.AlbedoColor = new Color(0.22f, 0.26f, 0.3f);
        uint layer = hideFromOwnCamera ? 1u << 19 : 1u;
        foreach (MeshInstance3D part in _parts)
            part.Layers = layer;
    }

    private void AddPart(string name, Mesh mesh, Vector3 position, Vector3 rotation, Material material)
    {
        var part = new MeshInstance3D
        {
            Name = name,
            Mesh = mesh,
            Position = position,
            Rotation = rotation,
            MaterialOverride = material
        };
        AddChild(part);
        _parts.Add(part);
    }

    private static StandardMaterial3D NewMaterial() => new()
    {
        Metallic = 0.06f,
        Roughness = 0.83f,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled
    };

    private static ArrayMesh BuildPrism(float lowerHalfWidth, float lowerHalfLength,
        float upperHalfWidth, float upperHalfLength, float corner, float lowerY, float upperY)
    {
        using var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        Vector3[] lower = Ring(lowerHalfWidth, lowerHalfLength, corner, lowerY);
        Vector3[] upper = Ring(upperHalfWidth, upperHalfLength, corner, upperY);
        void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            surface.SetNormal(normal);
            surface.AddVertex(a);
            surface.AddVertex(b);
            surface.AddVertex(c);
        }
        for (int i = 0; i < lower.Length; i++)
        {
            int next = (i + 1) % lower.Length;
            Triangle(new Vector3(0, upperY, 0), upper[i], upper[next], Vector3.Up);
            Triangle(new Vector3(0, lowerY, 0), lower[next], lower[i], Vector3.Down);
            Vector3 edge = lower[next] - lower[i];
            Vector3 normal = new Vector3(edge.Z, 0, -edge.X).Normalized();
            Triangle(lower[i], lower[next], upper[next], normal);
            Triangle(lower[i], upper[next], upper[i], normal);
        }
        return surface.Commit();
    }

    // One closed belt per side. Its side face sits clear of the hull; wheels protrude
    // from that face, so there are no coplanar guard/track layers to flicker.
    private static ArrayMesh BuildTrackBelt()
    {
        Vector2[] outline =
        [
            new(-1.18f, 0.14f), new(-1.45f, 0.23f), new(-1.53f, 0.38f),
            new(-1.41f, 0.53f), new(-1.12f, 0.65f), new(1.12f, 0.65f),
            new(1.41f, 0.53f), new(1.53f, 0.38f), new(1.45f, 0.23f),
            new(1.18f, 0.14f)
        ];
        using var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        static Vector3 Point(float x, Vector2 p) => new(x, p.Y, p.X);
        void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            surface.SetNormal(normal);
            surface.AddVertex(a);
            surface.AddVertex(b);
            surface.AddVertex(c);
        }
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
            Triangle(new Vector3(-0.13f, 0.39f, 0), Point(-0.13f, b), Point(-0.13f, a), Vector3.Left);
            Triangle(new Vector3(0.13f, 0.39f, 0), Point(0.13f, a), Point(0.13f, b), Vector3.Right);
            Vector2 edge = b - a;
            Vector3 normal = new Vector3(0, edge.X, -edge.Y).Normalized();
            Triangle(Point(-0.13f, a), Point(-0.13f, b), Point(0.13f, b), normal);
            Triangle(Point(-0.13f, a), Point(0.13f, b), Point(0.13f, a), normal);
        }
        return surface.Commit();
    }

    private static Vector3[] Ring(float halfWidth, float halfLength, float corner, float y) =>
    [
        new(-halfWidth + corner, y, -halfLength),
        new(halfWidth - corner, y, -halfLength),
        new(halfWidth, y, -halfLength + corner),
        new(halfWidth, y, halfLength - corner),
        new(halfWidth - corner, y, halfLength),
        new(-halfWidth + corner, y, halfLength),
        new(-halfWidth, y, halfLength - corner),
        new(-halfWidth, y, -halfLength + corner)
    ];
}
