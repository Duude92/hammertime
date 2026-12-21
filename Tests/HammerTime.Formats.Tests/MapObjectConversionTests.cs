using System.Drawing;
using System.Numerics;
using HammerTime.Formats.Map;
using Sledge.BspEditor.Primitives;
using SledgeFormats = Sledge.Formats.Map.Objects;

namespace HammerTime.Formats.Tests;

public class MapObjectConversionTests
{
    [Fact]
    public void Entity_FromFmt_And_WriteEntity_RoundTripPropertiesOriginAndFlags()
    {
        var ung = new UniqueNumberGenerator();
        var fmtEntity = new SledgeFormats.Entity
        {
            ClassName = "info_player_start",
            SpawnFlags = 3,
            Color = Color.FromArgb(255, 0, 255, 0)
        };
        fmtEntity.Properties["origin"] = "16 -32 64";
        fmtEntity.Properties["targetname"] = "spawn_1";

        var sledgeEntity = Entity.FromFmt(fmtEntity, ung);

        Assert.Equal("info_player_start", sledgeEntity.EntityData.Name);
        Assert.Equal(3, sledgeEntity.EntityData.Flags);
        Assert.Equal(new Vector3(16, -32, 64), sledgeEntity.Origin);
        Assert.Equal("spawn_1", sledgeEntity.EntityData.GetStringProperty("targetname", ""));
        Assert.False(sledgeEntity.EntityData.Properties.ContainsKey("origin"));

        var written = Entity.WriteEntity(sledgeEntity);
        Assert.Equal("info_player_start", written.ClassName);
        Assert.Equal(3, written.SpawnFlags);
        Assert.Equal("spawn_1", written.Properties["targetname"]);
        Assert.Equal("16 -32 64", written.Properties["origin"]);
    }

    [Fact]
    public void Solid_FromFmt_And_WriteSolid_PreservesSixBoxFaces()
    {
        var ung = new UniqueNumberGenerator();
        var box = new Sledge.DataStructures.Geometric.Box(new Vector3(-16, -16, -16), new Vector3(16, 16, 16));
        var fmtSolid = new SledgeFormats.Solid
        {
            Color = Color.FromArgb(255, 128, 128, 255)
        };

        foreach (var faceVerts in box.GetBoxFaces())
        {
            var plane = new Sledge.DataStructures.Geometric.Plane(faceVerts[0], faceVerts[1], faceVerts[2]);
            fmtSolid.Faces.Add(new SledgeFormats.Face
            {
                TextureName = "AAATRIGGER",
                Plane = new System.Numerics.Plane(plane.Normal, plane.D),
                UAxis = Vector3.UnitX,
                VAxis = Vector3.UnitY,
                XScale = 1,
                YScale = 1
            });
        }

        // Uses InternalsVisibleTo in HammerTime.Formats.csproj
        var sledgeSolid = Solid.FromFmt(fmtSolid, ung);
        Assert.Equal(6, sledgeSolid.Faces.Count());
        Assert.All(sledgeSolid.Faces, f => Assert.Equal("AAATRIGGER", f.Texture.Name));

        var written = Solid.WriteSolid(sledgeSolid);
        Assert.Equal(6, written.Faces.Count);
        Assert.Equal(fmtSolid.Color, written.Color);
    }
}
