using FrostySdk;
using FrostySdk.IO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShaderDataPlugin
{
    public class ShaderSolution
    {
        public uint unkIndex;
        // hash of solution state
        public ulong stateHash;
        public ushort unk1;
        public byte renderFlags;
        // maps to SurfaceShaderType
        public byte surfaceType;
        // maps to ShaderBlendMode
        public byte blendMode;
        // maps to DispatchBlendMode
        public byte dispatchBlendMode;
        public uint pad1;
        public byte[] pad2;
        public ulong state;
        public ulong vertexPermutationIndex;
        public ulong pixelPermutationIndex;
        public ulong geometryPermutationIndex;
        public ulong hullPermutationIndex;
        public ulong domainPermutationIndex;
        public ulong bfvUnk1;
        public ulong bfvUnk2;
        public ulong bfvUnk3;
        public ulong vertexConstantsIndex;
        public ulong pixelConstantsIndex;
        public ulong daiUnk1;
        public ulong daiUnk2;
        public ulong hullConstantsIndex;
        public ulong domainConstantsIndex;
        public ulong geometryConstantsIndex;
        public ulong bfvUnk4;
        public ulong bfvUnk5;
        public ulong bfvUnk6;
        public byte[] data;
        public Guid genericShaderSolutionHash;
        public byte[] unkData;

        public ShaderSolution(NativeReader reader, uint version)
        {
            // BF1 doesn't have a solution state hash
            if (version != (int)ShaderDBVersion.Battlefield1)
            {
                if (version == (int)ShaderDBVersion.BattlefieldV || (version == (int)ShaderDBVersion.NFSPayback_MECatalyst && ProfilesLibrary.DataVersion == (int)ProfileVersion.MirrorsEdgeCatalyst))
                    unkIndex = reader.ReadUInt(); // seems to be some sort of index
                else
                    stateHash = reader.ReadULong();
            }
            if (version == (int)ShaderDBVersion.Anthem
            || version == (int)ShaderDBVersion.StarWarsSquadrons
            || version == (int)ShaderDBVersion.PvZBattleForNeighborville
            || version == (int)ShaderDBVersion.NFSHeat
            || version == (int)ShaderDBVersion.NFSUnbound)
            {
                unk1 = reader.ReadUShort();
            }
            else
            {
                renderFlags = reader.ReadByte();
            }

            surfaceType = reader.ReadByte();
            blendMode = reader.ReadByte();
            dispatchBlendMode = reader.ReadByte();
            switch ((ShaderDBVersion)version)
            {
                case ShaderDBVersion.Battlefield4:
                case ShaderDBVersion.DragonAgeInquisition:
                case ShaderDBVersion.PvZGardenWarfare1:
                case ShaderDBVersion.NFSRivals:
                case ShaderDBVersion.NFS2015_PvZGardenWarfare2:
                case ShaderDBVersion.StarWarsBattlefront1:
                case ShaderDBVersion.NFSPayback_MECatalyst:
                case ShaderDBVersion.MassEffectAndromeda:
                case ShaderDBVersion.Battlefield1:
                    if (version == (int)ShaderDBVersion.NFSPayback_MECatalyst && ProfilesLibrary.DataVersion == (int)ProfileVersion.MirrorsEdgeCatalyst)
                        break;
                    pad1 = reader.ReadUInt();
                    break;
                case ShaderDBVersion.BattlefieldV:
                    break;
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.StarWarsSquadrons:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                case ShaderDBVersion.NFSUnbound:
                    // these games have an extra 3 bytes here
                    pad2 = reader.ReadBytes(3);
                    break;
                default:
                    break;
            }
            state = reader.ReadULong();
            vertexPermutationIndex = reader.ReadULong();
            pixelPermutationIndex = reader.ReadULong();
            geometryPermutationIndex = reader.ReadULong();
            hullPermutationIndex = reader.ReadULong();
            domainPermutationIndex = reader.ReadULong();
            if (version == (int)ShaderDBVersion.BattlefieldV || version == (int)ShaderDBVersion.NFSUnbound)
            {
                // BFV has extra permutation indices for its new (unknown) permutation types
                // also present in NFS Unbound, seems to be unused
                bfvUnk1 = reader.ReadULong();
                bfvUnk2 = reader.ReadULong();
                bfvUnk3 = reader.ReadULong();
            }
            vertexConstantsIndex = reader.ReadULong();
            pixelConstantsIndex = reader.ReadULong();
            if (version == (int)ShaderDBVersion.DragonAgeInquisition)
            {
                // DAI has 2 extra index refs compared to other FB2013 games, probably for hull and domain constants
                daiUnk1 = reader.ReadULong();
                daiUnk2 = reader.ReadULong();
            }
            if (version > (int)ShaderDBVersion.NFSRivals)
            {
                hullConstantsIndex = reader.ReadULong();
                domainConstantsIndex = reader.ReadULong();
                geometryConstantsIndex = reader.ReadULong();
                if (version == (int)ShaderDBVersion.BattlefieldV || version == (int)ShaderDBVersion.NFSUnbound)
                {
                    // BFV has extra constants indices for its new (unknown) permutation types
                    // also present in NFS Unbound, seems to be unused
                    bfvUnk4 = reader.ReadULong();
                    bfvUnk5 = reader.ReadULong();
                    bfvUnk6 = reader.ReadULong();
                }
                switch ((ShaderDBVersion)version)
                {
                    case ShaderDBVersion.NFS2015_PvZGardenWarfare2:
                    case ShaderDBVersion.StarWarsBattlefront1:
                    case ShaderDBVersion.StarWarsBattlefront2Alpha:
                    case ShaderDBVersion.NFSPayback_MECatalyst:
                    case ShaderDBVersion.MassEffectAndromeda:
                    case ShaderDBVersion.Battlefield1:
                    case ShaderDBVersion.BattlefieldV:
                        if (version == (int)ShaderDBVersion.MassEffectAndromeda || version == (int)ShaderDBVersion.StarWarsBattlefront2Alpha
                        || (version == (int)ShaderDBVersion.NFSPayback_MECatalyst && ProfilesLibrary.DataVersion != (int)ProfileVersion.MirrorsEdgeCatalyst))
                            data = reader.ReadBytes(32);
                        else
                            data = reader.ReadBytes(24);
                        genericShaderSolutionHash = reader.ReadGuid();
                        break;
                    case ShaderDBVersion.Anthem:
                        data = reader.ReadBytes(40);
                        genericShaderSolutionHash = reader.ReadGuid();
                        unkData = reader.ReadBytes(8);
                        break;
                    case ShaderDBVersion.StarWarsSquadrons:
                        data = reader.ReadBytes(32);
                        genericShaderSolutionHash = reader.ReadGuid();
                        unkData = reader.ReadBytes(8);
                        break;
                    case ShaderDBVersion.PvZBattleForNeighborville:
                    case ShaderDBVersion.NFSHeat:
                        data = reader.ReadBytes(7 * sizeof(ulong));
                        genericShaderSolutionHash = reader.ReadGuid();
                        break;
                    case ShaderDBVersion.NFSUnbound:
                        data = reader.ReadBytes(72);
                        genericShaderSolutionHash = reader.ReadGuid();
                        unkData = reader.ReadBytes(32);
                        break;
                    default:
                        genericShaderSolutionHash = reader.ReadGuid();
                        break;
                }
            }
        }

        public void Write(NativeWriter writer, uint version)
        {
            if (version != (int)ShaderDBVersion.Battlefield1)
            {
                if (version == (int)ShaderDBVersion.BattlefieldV || (version == (int)ShaderDBVersion.NFSPayback_MECatalyst && ProfilesLibrary.DataVersion == (int)ProfileVersion.MirrorsEdgeCatalyst))
                    writer.Write(unkIndex);
                else
                    writer.Write(stateHash);
            }
            if (version == (int)ShaderDBVersion.Anthem
            || version == (int)ShaderDBVersion.StarWarsSquadrons
            || version == (int)ShaderDBVersion.PvZBattleForNeighborville
            || version == (int)ShaderDBVersion.NFSHeat
            || version == (int)ShaderDBVersion.NFSUnbound)
            {
                writer.Write(unk1);
            }
            else
            {
                writer.Write(renderFlags);
            }

            writer.Write(surfaceType);
            writer.Write(blendMode);
            writer.Write(dispatchBlendMode);
            switch ((ShaderDBVersion)version)
            {
                case ShaderDBVersion.Battlefield4:
                case ShaderDBVersion.DragonAgeInquisition:
                case ShaderDBVersion.PvZGardenWarfare1:
                case ShaderDBVersion.NFSRivals:
                case ShaderDBVersion.NFS2015_PvZGardenWarfare2:
                case ShaderDBVersion.StarWarsBattlefront1:
                case ShaderDBVersion.NFSPayback_MECatalyst:
                case ShaderDBVersion.MassEffectAndromeda:
                case ShaderDBVersion.Battlefield1:
                    if (version == (int)ShaderDBVersion.NFSPayback_MECatalyst && ProfilesLibrary.DataVersion == (int)ProfileVersion.MirrorsEdgeCatalyst)
                        break;
                    writer.Write(pad1);
                    break;
                case ShaderDBVersion.BattlefieldV:
                    break;
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.StarWarsSquadrons:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                case ShaderDBVersion.NFSUnbound:
                    writer.Write(pad2);
                    break;
                default:
                    break;
            }
            writer.Write(state);
            writer.Write(vertexPermutationIndex);
            writer.Write(pixelPermutationIndex);
            writer.Write(geometryPermutationIndex);
            writer.Write(hullPermutationIndex);
            writer.Write(domainPermutationIndex);
            if (version == (int)ShaderDBVersion.BattlefieldV || version == (int)ShaderDBVersion.NFSUnbound)
            {
                writer.Write(bfvUnk1);
                writer.Write(bfvUnk2);
                writer.Write(bfvUnk3);
            }
            writer.Write(vertexConstantsIndex);
            writer.Write(pixelConstantsIndex);
            if (version == (int)ShaderDBVersion.DragonAgeInquisition)
            {
                writer.Write(daiUnk1);
                writer.Write(daiUnk2);
            }
            if (version > (int)ShaderDBVersion.NFSRivals)
            {
                writer.Write(hullConstantsIndex);
                writer.Write(domainConstantsIndex);
                writer.Write(geometryConstantsIndex);
                if (version == (int)ShaderDBVersion.BattlefieldV || version == (int)ShaderDBVersion.NFSUnbound)
                {
                    writer.Write(bfvUnk4);
                    writer.Write(bfvUnk5);
                    writer.Write(bfvUnk6);
                }
                switch ((ShaderDBVersion)version)
                {
                    case ShaderDBVersion.NFS2015_PvZGardenWarfare2:
                    case ShaderDBVersion.StarWarsBattlefront1:
                    case ShaderDBVersion.StarWarsBattlefront2Alpha:
                    case ShaderDBVersion.NFSPayback_MECatalyst:
                    case ShaderDBVersion.MassEffectAndromeda:
                    case ShaderDBVersion.Battlefield1:
                    case ShaderDBVersion.BattlefieldV:
                    case ShaderDBVersion.PvZBattleForNeighborville:
                    case ShaderDBVersion.NFSHeat:
                        writer.Write(data);
                        writer.Write(genericShaderSolutionHash);
                        break;
                    case ShaderDBVersion.Anthem:
                    case ShaderDBVersion.StarWarsSquadrons:
                    case ShaderDBVersion.NFSUnbound:
                        writer.Write(data);
                        writer.Write(genericShaderSolutionHash);
                        writer.Write(unkData);
                        break;
                    default:
                        writer.Write(genericShaderSolutionHash);
                        break;
                }
            }
        }
    }
}
