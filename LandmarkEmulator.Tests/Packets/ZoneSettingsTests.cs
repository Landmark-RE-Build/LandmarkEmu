namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The live zone-entry captures decode, field by field, to the values the named models document (0.695 readers
    /// FUN_142c246b0 / FUN_142c1ddf0 / FUN_142c236c0), and re-encode to the same bytes.
    /// </summary>
    public class ZoneSettingsTests
    {
        /// <summary>
        /// The live capture's SendZoneDetails body: zone OpenBetaGeometry_406 (type 5), Sky.xml, world 2, and continent 406's
        /// settings and bitmaps. The server sent it as this hex until rewrite step W3.2; it now builds it from the named
        /// values (<see cref="SendZoneDetails.Live406"/>), which must give these bytes.
        /// </summary>
        private static readonly byte[] LiveZoneDetails406 = Wire.Hex("14-00-00-00-4F-70-65-6E-42-65-74-61-47-65-6F-6D-65-74-72-79-5F-34-30-36-05-00-00-00-00-07-00-00-00-53-6B-79-2E-78-6D-6C-00-00-00-00-96-01-00-00-FF-FF-FF-FF-FF-FF-FF-FF-96-01-00-00-02-00-00-00-10-8F-08-00-96-01-00-00-05-00-00-00-4C-B8-08-00-15-00-00-00-4F-70-65-6E-42-65-74-61-43-6F-6E-74-69-6E-65-6E-74-5F-34-30-36-21-00-00-00-4F-70-65-6E-42-65-74-61-5F-44-6F-5F-4E-4F-54-5F-43-68-61-6E-67-65-54-68-69-73-54-65-78-74-5F-31-36-00-00-00-00-00-00-44-40-00-00-00-00-E0-84-43-41-00-00-00-00-00-40-9F-40-00-00-00-00-11-81-43-41-00-00-00-00-00-40-BF-40-00-00-00-00-00-40-AF-40-00-00-00-00-00-40-BF-40-01-00-1A-00-00-00-43-6F-6E-74-69-6E-65-6E-74-5F-42-69-6F-6D-65-49-64-73-5F-34-30-36-2E-62-6D-70-CD-CC-CC-40-17-00-00-00-43-6F-6E-74-69-6E-65-6E-74-5F-53-68-61-70-65-5F-34-30-36-2E-62-6D-70-CD-CC-CC-40-20-00-00-00-43-6F-6E-74-69-6E-65-6E-74-5F-48-65-69-67-68-74-4C-61-79-65-72-49-64-73-5F-34-30-36-2E-62-6D-70-00-00-C8-43-10-27-00-00-00-00-80-3E-00-00-80-3E-00-00-80-3E-00-00-40-3F-00-00-00-3F-00-00-00-40-03-00-00-00-0A-D7-23-3C-00-40-9C-44-00-C0-41-45-00-00-F0-41-01-00-00-00-00-00-00-00-00-6E-A7-40-DA-01-00-00-00-00-00-00-00-B5-36-00-00-01-00-00-80-3E-CD-CC-CC-3D-01-00-00-00-00-00-00-00-00");

        /// <summary>The live capture's ClientGameSettings body (37 bytes; the server's hex body until rewrite step W3.2).</summary>
        private static readonly byte[] LiveClientGameSettings =
            Wire.Hex("00000000 0A000000 00000000 00 0000803F 00000000 01000000 00000000 00004041 0000DC42");

        [Fact]
        public void ZoneDetails_TheServerSends_AreTheLiveCapture()
        {
            Assert.Equal(LiveZoneDetails406, Wire.Write(SendZoneDetails.Live406()));
            Assert.Equal(LiveZoneDetails406, WorldEntry.ZoneDetails);
        }

        [Fact]
        public void ClientGameSettings_TheServerSends_AreTheLiveCapture()
            => Assert.Equal(LiveClientGameSettings, Wire.Write(ClientGameSettings.Live()));

        [Fact]
        public void ZoneDetailsCapture_NamedFields()
        {
            (SendZoneDetails d, uint left) = Wire.Read<SendZoneDetails>(LiveZoneDetails406);
            Assert.Equal(0u, left);
            Assert.Equal("OpenBetaGeometry_406", d.ZoneName);
            Assert.Equal(5u, d.ZoneType);               // BlockTerrain
            Assert.False(d.EncounterFlags);
            Assert.Equal("Sky.xml", d.SkyDefinition);
            Assert.Equal(0u, d.ZoneMode);
            Assert.Equal(406u, d.GeometryId);
            Assert.Equal(ulong.MaxValue, d.Slot50);
            Assert.Equal(406u, d.ZoneId);
            Assert.Equal(2u, d.WorldId);
            Assert.Equal(560912u, d.WorldNameId);
            Assert.False(d.IsNewbieZone);

            var c = d.Continent;
            Assert.Equal(406u, c.ContinentId);
            Assert.Equal(5u, c.ContinentVersion);
            Assert.Equal(571468u, c.ContinentNameId);
            Assert.Equal("OpenBetaContinent_406", c.ContinentName);
            Assert.Equal(40.0, c.VoxelSize);
            Assert.Equal(new[] { 2558400.0, 2000.0, 2556450.0 }, c.ContinentOffset);
            Assert.Equal(new[] { 8000.0, 4000.0, 8000.0 }, c.ContinentExtents);
            Assert.True(c.UseContinentMap);
            Assert.True(c.UseHeightLayerMap);
            Assert.Equal("Continent_BiomeIds_406.bmp", c.BiomeMap);
            Assert.Equal(6.4f, c.BiomeMapMetersPerTexel);
            Assert.Equal(400f, c.HeightLayerMapMetersPerTexel);
            Assert.Equal(10000u, c.ContinentMaxClaims);
            Assert.Equal(3u, c.ContinentMaterialNoiseOctaves);
            Assert.Equal(1250f, c.LayerStartDepth);
            Assert.Equal(3100f, c.LayerEndDepth);
            Assert.Equal(30f, c.OverlandCaveDensityPct);
            Assert.Equal(2999.0, c.OceanHeight);
            Assert.Equal(474u, c.OceanMaterialId);
            Assert.Equal(14005u, c.TeleportImageId);
            Assert.Equal(1u, c.ProceduralLayerType);
            Assert.Equal("", c.DistanceField);

            Assert.Equal(LiveZoneDetails406, Wire.Write(d));
        }

        [Fact]
        public void ClientGameSettingsCapture_NamedFields()
        {
            (ClientGameSettings s, uint left) = Wire.Read<ClientGameSettings>(LiveClientGameSettings);
            Assert.Equal(0u, left);
            Assert.Equal(37, LiveClientGameSettings.Length);
            Assert.Equal(10u, s.DefaultInteractionRange);
            Assert.False(s.MovementCheck);
            Assert.Equal(1f, s.GameTimeScalar);
            Assert.Equal(0u, s.SharedEquipmentRecord);
            Assert.Equal(1u, s.SharedExperienceRecord);
            Assert.Equal(12f, s.ImpactSpeedThreshold);
            Assert.Equal(110f, s.ImpactScale);
            Assert.Equal(LiveClientGameSettings, Wire.Write(s));
        }

        /// <summary>
        /// ClientBeginZoning: str, u32, 4 × f32, 4 × f32, str, u8 movement version (1, as the login MovementVersion),
        /// u32 zone mode, f32, u32 geometry id, u32 world, u32 zone, u32 world name, bool, bool, continent.
        /// </summary>
        [Fact]
        public void BeginZoning_CarriesMovementVersion1()
        {
            var zoning = new ClientBeginZoning
            {
                ZoneName = "Z", ZoneType = 5, SkyXml = "", GeometryId = 406, WorldId = 2, ZoneId = 406, WorldNameId = 560912
            };
            zoning.Continent.ContinentName = zoning.Continent.ContinentDescription = zoning.Continent.BiomeMap
                = zoning.Continent.ShapeMap = zoning.Continent.HeightLayerMap = zoning.Continent.DistanceField = "";
            byte[] body = Wire.Write(zoning);
            byte[] head = new Layout().U32(1).U8((byte)'Z').U32(5)
                .F32(0).F32(0).F32(0).F32(0).F32(0).F32(0).F32(0).F32(1)
                .U32(0).U8(1).U32(0).F32(0).U32(406).U32(2).U32(406).U32(560912).Bool(false).Bool(false).ToArray();
            Assert.Equal(head, body[..head.Length]);
        }
    }
}
