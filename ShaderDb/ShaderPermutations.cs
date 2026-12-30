using FrostySdk.IO;
using SharpDX;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShaderDataPlugin
{
    public class ShaderPermutation
    {
        public Guid ShaderGuid = default;
        public Guid ShaderBytecodeGuid = default;
        public uint ShaderSize = 0;
        public uint ConstantsIndex = 0;
        public uint ConstantFunctionBlocksIndex = 0;
        public uint TextureFunctionBlocksIndex = 0;
        public uint BufferFunctionBlocksIndex = 0;

        public long DbOffset = 0;
        public string DbPath = "";
        public byte[] ShaderSizeArray;

        public ShaderPermutation()
        {
        }

        public ShaderPermutation(NativeReader reader, string pathName, uint version)
        {
            if (version != (int)ShaderDBVersion.Anthem)
                ShaderGuid = reader.ReadGuid();
            if (version == (int)ShaderDBVersion.PvZBattleForNeighborville
            || version == (int)ShaderDBVersion.NFSHeat
            || version == (int)ShaderDBVersion.NFSUnbound)
            {
                // newer games don't embed bytecode in the database anymore
                // in its place is a GUID which is the name of a resource containing the shader bytecode
                ShaderBytecodeGuid = reader.ReadGuid();
            }
            else
            {
                ShaderSize = reader.ReadUInt();
                // get current offset and db path so we can return here and grab the embedded DXBC bytecode
                DbOffset = reader.Position;
                DbPath = pathName;
                ShaderSizeArray = reader.ReadBytes((int)ShaderSize);
            }

            if (version != (int)ShaderDBVersion.Anthem)
            {
                ConstantsIndex = reader.ReadUInt();
                ConstantFunctionBlocksIndex = reader.ReadUInt();
                TextureFunctionBlocksIndex = reader.ReadUInt();
                if (version > (int)ShaderDBVersion.NFSRivals)
                    BufferFunctionBlocksIndex = reader.ReadUInt();
            }
        }

        public virtual void Write(NativeWriter writer, uint version)
        {
            if (version != (int)ShaderDBVersion.Anthem)
                writer.Write(ShaderGuid);
            if (version == (int)ShaderDBVersion.PvZBattleForNeighborville
            || version == (int)ShaderDBVersion.NFSHeat
            || version == (int)ShaderDBVersion.NFSUnbound)
            {
                writer.Write(ShaderBytecodeGuid);
            }
            else
            {
                writer.Write(ShaderSize);
                writer.Write(ShaderSizeArray);
            }

            if (version != (int)ShaderDBVersion.Anthem)
            {
                writer.Write(ConstantsIndex);
                writer.Write(ConstantFunctionBlocksIndex);
                writer.Write(TextureFunctionBlocksIndex);
                if (version > (int)ShaderDBVersion.NFSRivals)
                    writer.Write(BufferFunctionBlocksIndex);
            }
        }
    }

    public class VertexShaderPermutation : ShaderPermutation
    {
        private List<byte> unkArray1 = new List<byte>();
        private List<byte[]> unkArray2 = new List<byte[]>();
        private List<string> unkArray3 = new List<string>();
        private List<byte[]> unkArray4 = new List<byte[]>();
        private byte[] unknown;

        public VertexShaderPermutation()
        {
        }

        public VertexShaderPermutation(NativeReader reader, string pathName, uint version)
            : base(reader, pathName, version)
        {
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
                case ShaderDBVersion.BattlefieldV:
                    {
                        // more bytecode, not really sure what exactly it's used for
                        uint count = reader.ReadUInt();
                        for (int i = 0; i < count; i++)
                            unkArray1.Add(reader.ReadByte());

                        // some struct array; the first member is an int32 that represents the index
                        count = reader.ReadUInt();
                        for (int i = 0; i < count; ++i)
                            unkArray2.Add(reader.ReadBytes(24));

                        if (version < (int)ShaderDBVersion.NFS2015_PvZGardenWarfare2)
                        {
                            // list of strings presumably for each texcoord; haven't seen them say anything other than TEXCOORD
                            count = reader.ReadUInt();
                            for (int strIt = 0; strIt < count; ++strIt)
                                unkArray3.Add(reader.ReadNullTerminatedString());
                        }

                        if (version != (int)ShaderDBVersion.NFSRivals)
                        {
                            // some array of 4 byte structs
                            count = reader.ReadUInt();
                            for (int i = 0; i < count; ++i)
                                unkArray4.Add(reader.ReadBytes(4));
                        }
                        unknown = reader.ReadBytes(4);
                        break;
                    }
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                case ShaderDBVersion.NFSUnbound:
                    // permutation ends here for newer games
                    break;
                default:
                    break;
            }
        }

        public override void Write(NativeWriter writer, uint version)
        {
            base.Write(writer, version);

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
                case ShaderDBVersion.BattlefieldV:
                    {
                        writer.Write((uint)unkArray1.Count);
                        foreach (byte unk in unkArray1)
                            writer.Write(unk);

                        writer.Write((uint)unkArray2.Count);
                        foreach (byte[] unk in unkArray2)
                            writer.Write(unk);

                        if (version < (int)ShaderDBVersion.NFS2015_PvZGardenWarfare2)
                        {
                            writer.Write((uint)unkArray3.Count);
                            foreach (string unk in unkArray3)
                                writer.WriteNullTerminatedString(unk);
                        }

                        if (version != (int)ShaderDBVersion.NFSRivals)
                        {
                            writer.Write((uint)unkArray4.Count);
                            foreach (byte[] unk in unkArray4)
                                writer.Write(unk);
                        }
                        writer.Write(unknown);
                        break;
                    }
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                case ShaderDBVersion.NFSUnbound:
                    // permutation ends here for newer games
                    break;
                default:
                    break;
            }
        }
    }

    public class PixelShaderPermutation : ShaderPermutation
    {
        private uint unknown;

        public PixelShaderPermutation()
        {
        }

        public PixelShaderPermutation(NativeReader reader, string pathName, uint version)
            : base(reader, pathName, version)
        {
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
                case ShaderDBVersion.BattlefieldV:
                    // unknown
                    unknown = reader.ReadUInt();
                    break;
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                case ShaderDBVersion.NFSUnbound:
                    break;
                default:
                    break;
            }
        }

        public override void Write(NativeWriter writer, uint version)
        {
            base.Write(writer, version);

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
                case ShaderDBVersion.BattlefieldV:
                    writer.Write(unknown);
                    break;
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                case ShaderDBVersion.NFSUnbound:
                    break;
                default:
                    break;
            }
        }
    }

    public class GeometryShaderPermutation
    {
        private Guid guid;
        private uint bytecodeSize;
        private byte[] bytecode;
        private byte[] unknown;

        public GeometryShaderPermutation()
        {
        }

        public GeometryShaderPermutation(NativeReader reader)
        {
            guid = reader.ReadGuid();
            // size of DXBC bytecode
            bytecodeSize = reader.ReadUInt();
            // DXBC bytecode for this shader
            bytecode = reader.ReadBytes((int)bytecodeSize);
            // unknown data
            unknown = reader.ReadBytes(4);
        }

        public void Write(NativeWriter writer)
        {
            writer.Write(guid);
            writer.Write(bytecodeSize);
            writer.Write(bytecode);
            writer.Write(unknown);
        }
    }

    public class HullShaderPermutation : ShaderPermutation
    {
        private uint unknown;

        public HullShaderPermutation()
        {
        }

        public HullShaderPermutation(NativeReader reader, string pathName, uint version)
            : base(reader, pathName, version)
        {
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
                case ShaderDBVersion.BattlefieldV:
                    // unknown
                    unknown = reader.ReadUInt();
                    break;
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                case ShaderDBVersion.NFSUnbound:
                    break;
                default:
                    break;
            }
        }

        public override void Write(NativeWriter writer, uint version)
        {
            base.Write(writer, version);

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
                case ShaderDBVersion.BattlefieldV:
                    writer.Write(unknown);
                    break;
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                case ShaderDBVersion.NFSUnbound:
                    break;
                default:
                    break;
            }
        }
    }

    public class DomainShaderPermutation : ShaderPermutation
    {
        private uint unknown;

        public DomainShaderPermutation()
        {
        }

        public DomainShaderPermutation(NativeReader reader, string pathName, uint version)
            : base(reader, pathName, version)
        {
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
                case ShaderDBVersion.BattlefieldV:
                    // unknown
                    unknown = reader.ReadUInt();
                    break;
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                case ShaderDBVersion.NFSUnbound:
                    break;
                default:
                    break;
            }
        }

        public override void Write(NativeWriter writer, uint version)
        {
            base.Write(writer, version);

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
                case ShaderDBVersion.BattlefieldV:
                    writer.Write(unknown);
                    break;
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                case ShaderDBVersion.NFSUnbound:
                    break;
                default:
                    break;
            }
        }
    }

    public class AnthemUnkStruct
    {
        private byte unk1;
        private Guid unk2;
        private byte unk3;
        private byte unk4;
        private byte unk5;
        private uint unk6;
        private uint unk7;
        private uint unk8;
        private uint unk9;

        public AnthemUnkStruct(NativeReader reader)
        {
            // probably some index
            unk1 = reader.ReadByte();
            unk2 = reader.ReadGuid();
            // unknown
            unk3 = reader.ReadByte();
            unk4 = reader.ReadByte();
            unk5 = reader.ReadByte();
            // likely the shader constants index
            unk6 = reader.ReadUInt();
            // likely the constant function block index
            unk7 = reader.ReadUInt();
            // likely the texture function block index
            unk8 = reader.ReadUInt();
            // likely the buffer function block index
            unk9 = reader.ReadUInt();
        }

        public void Write(NativeWriter writer)
        {
            writer.Write(unk1);
            writer.Write(unk2);
            writer.Write(unk3);
            writer.Write(unk4);
            writer.Write(unk5);
            writer.Write(unk6);
            writer.Write(unk7);
            writer.Write(unk8);
            writer.Write(unk9);
        }
    }

    public class AnthemUnkStruct1
    {
        private List<int> unkArray1 = new List<int>();
        private List<List<uint>> unkIndices = new List<List<uint>>();
        private List<byte> unkArray2 = new List<byte>();

        public AnthemUnkStruct1(NativeReader reader)
        {
            // some array of ints
            int count = reader.ReadInt();
            for (int i = 0; i < count; ++i)
                unkArray1.Add(reader.ReadInt());

            // 8 arrays that seem to contain indices
            for (int i = 0; i < 8; ++i)
            {
                List<uint> indices = new List<uint>();

                count = reader.ReadInt();
                for (int j = 0; j < count; ++j)
                    indices.Add(reader.ReadUInt());

                unkIndices.Add(indices);
            }

            // unknown
            count = reader.ReadInt();
            for (int i = 0; i < count; ++i)
                unkArray2.Add(reader.ReadByte());
        }

        public void Write(NativeWriter writer)
        {
            writer.Write(unkArray1.Count);
            foreach (int i in unkArray1)
                writer.Write(i);

            foreach (List<uint> indices in unkIndices)
            {
                writer.Write(indices.Count);
                foreach (uint i in indices)
                    writer.Write(i);
            }

            writer.Write(unkArray2.Count);
            foreach (byte unk in unkArray2)
                writer.Write(unk);
        }
    }

    public class BFVUnkShaderPermutation : ShaderPermutation
    {
        private uint unk1;
        private uint unk2;

        public BFVUnkShaderPermutation()
        {
        }

        public BFVUnkShaderPermutation(NativeReader reader, string pathName, uint version)
            : base(reader, pathName, version)
        {
            // unknown
            unk1 = reader.ReadUInt();
            unk2 = reader.ReadUInt();
        }

        public override void Write(NativeWriter writer, uint version)
        {
            base.Write(writer, version);

            writer.Write(unk1);
            writer.Write(unk2);
        }
    }

    public class BFVUnkShaderPermutation1 : ShaderPermutation
    {
        private uint unk1;
        private uint unk2;
        private uint unk3;
        private uint unk4;
        private uint unk5;

        public BFVUnkShaderPermutation1()
        {
        }

        public BFVUnkShaderPermutation1(NativeReader reader, string pathName, uint version)
            : base(reader, pathName, version)
        {
            // unknown
            unk1 = reader.ReadUInt();
            unk2 = reader.ReadUInt();
            unk3 = reader.ReadUInt();
            unk4 = reader.ReadUInt();
            unk5 = reader.ReadUInt();
        }

        public override void Write(NativeWriter writer, uint version)
        {
            base.Write(writer, version);

            writer.Write(unk1);
            writer.Write(unk2);
            writer.Write(unk3);
            writer.Write(unk4);
            writer.Write(unk5);
        }
    }
}
