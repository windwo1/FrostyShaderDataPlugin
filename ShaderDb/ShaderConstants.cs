using FrostySdk;
using FrostySdk.Attributes;
using FrostySdk.IO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShaderDataPlugin
{
    public class TextureConstant
    {
        public byte index { get; set; }
        public byte textureType { get; set; }
        // 144 bytes long
        public string name { get; set; }
        public uint nameHash { get; set; }

        private ushort unk1;
        private ulong unk2;
        private byte[] unk3;

        public TextureConstant(NativeReader reader, uint version)
        {
            ShaderDBVersion ver = (ShaderDBVersion)version;
            if (ver == ShaderDBVersion.StarWarsBattlefront2Alpha
            || (ver == ShaderDBVersion.NFSPayback_MECatalyst && ProfilesLibrary.DataVersion != (int)ProfileVersion.MirrorsEdgeCatalyst) // they use the same version, yet here we are
            || ver == ShaderDBVersion.StarWarsSquadrons
            || ver == ShaderDBVersion.PvZBattleForNeighborville
            || ver == ShaderDBVersion.NFSHeat
            || ver == ShaderDBVersion.NFSUnbound)
            {
                nameHash = reader.ReadUInt();
                index = reader.ReadByte();
                textureType = reader.ReadByte();
                unk1 = reader.ReadUShort();
                unk2 = reader.ReadULong();
            }
            else
            {
                index = reader.ReadByte();
                textureType = reader.ReadByte();
                unk3 = reader.ReadBytes(6);
                name = reader.ReadSizedString(144);
            }
        }

        public void Write(NativeWriter writer, uint version)
        {
            ShaderDBVersion ver = (ShaderDBVersion)version;
            if (ver == ShaderDBVersion.StarWarsBattlefront2Alpha
            || (ver == ShaderDBVersion.NFSPayback_MECatalyst && ProfilesLibrary.DataVersion != (int)ProfileVersion.MirrorsEdgeCatalyst) // they use the same version, yet here we are
            || ver == ShaderDBVersion.StarWarsSquadrons
            || ver == ShaderDBVersion.PvZBattleForNeighborville
            || ver == ShaderDBVersion.NFSHeat
            || ver == ShaderDBVersion.NFSUnbound)
            {
                writer.Write(nameHash);
                writer.Write(index);
                writer.Write(textureType);
                writer.Write(unk1);
                writer.Write(unk2);
            }
            else
            {
                writer.Write(index);
                writer.Write(textureType);
                writer.Write(unk3);
                writer.WriteFixedSizedString(name, 144);
            }
        }
    }

    public class ExternalValueConstant
    {
        public Guid paramDbKeySerialized { get; set; }
        // 32 bytes long
        public string name { get; set; }
        // param name hash
        public uint handle { get; set; }
        public ushort index { get; set; }
        public ushort arraySize { get; set; }
        public byte size { get; set; }
        public byte required { get; set; }
        public byte type { get; set; }
        // vec4 / array of 4 floats
        public dynamic defaultValue { get; set; }

        private byte unknown;
        private byte[] unboundUnknown;

        public ExternalValueConstant(NativeReader reader, uint version)
        {
            if ((ShaderDBVersion)version == ShaderDBVersion.NFSUnbound)
            {
                // ParamDbKeySerialized, used for accessing shader parameters via ShaderParameterEntity and other similar game objects
                paramDbKeySerialized = reader.ReadGuid();
            }
            name = reader.ReadSizedString(32);

            if ((ShaderDBVersion)version != ShaderDBVersion.NFSUnbound)
                handle = reader.ReadUInt();
            index = reader.ReadUShort();
            arraySize = reader.ReadUShort();
            size = reader.ReadByte();
            required = reader.ReadByte();
            type = reader.ReadByte();
            unknown = reader.ReadByte();
            defaultValue = TypeLibrary.CreateObject("Vec4");
            defaultValue.x = reader.ReadFloat();
            defaultValue.y = reader.ReadFloat();
            defaultValue.z = reader.ReadFloat();
            defaultValue.w = reader.ReadFloat();

            if ((ShaderDBVersion)version == ShaderDBVersion.NFSUnbound)
            {
                // unknown data
                unboundUnknown = reader.ReadBytes(8);
            }
        }

        public void Write(NativeWriter writer, uint version)
        {
            if ((ShaderDBVersion)version == ShaderDBVersion.NFSUnbound)
            {
                writer.Write(paramDbKeySerialized);
            }
            writer.WriteFixedSizedString(name, 32);
            if ((ShaderDBVersion)version != ShaderDBVersion.NFSUnbound)
                writer.Write(handle);
            writer.Write(index);
            writer.Write(arraySize);
            writer.Write(size);
            writer.Write(required);
            writer.Write(type);
            writer.Write(unknown);
            writer.Write(defaultValue.x);
            writer.Write(defaultValue.y);
            writer.Write(defaultValue.z);
            writer.Write(defaultValue.w);

            if ((ShaderDBVersion)version == ShaderDBVersion.NFSUnbound)
            {
                writer.Write(unboundUnknown);
            }
        }
    }

    public class ExternalTextureConstant
    {
        public Guid paramDbKeySerialized { get; set; }
        // 32 bytes long
        public string name { get; set; }
        // param name hash
        public uint handle { get; set; }
        public ushort index { get; set; }
        public byte textureType { get; set; }
        public byte flags { get; set; }

        private ushort sw1Unk1;
        private ushort sw1Unk2;
        private byte[] unboundUnknown;

        public ExternalTextureConstant(NativeReader reader, uint version)
        {
            if ((ShaderDBVersion)version == ShaderDBVersion.NFSUnbound)
            {
                // ParamDbKeySerialized, used for accessing shader parameters via ShaderParameterEntity and other similar game objects
                paramDbKeySerialized = reader.ReadGuid();
            }

            name = reader.ReadSizedString(32);
            if ((ShaderDBVersion)version != ShaderDBVersion.NFSUnbound)
                handle = reader.ReadUInt();
            index = reader.ReadUShort();
            if ((ShaderDBVersion)version == ShaderDBVersion.StarWarsSquadrons)
                sw1Unk1 = reader.ReadUShort();
            textureType = reader.ReadByte();
            flags = reader.ReadByte();
            if ((ShaderDBVersion)version == ShaderDBVersion.StarWarsSquadrons)
                sw1Unk2 = reader.ReadUShort();
            if ((ShaderDBVersion)version == ShaderDBVersion.NFSUnbound)
                unboundUnknown = reader.ReadBytes(12); // 12 byte unknown data
        }

        public void Write(NativeWriter writer, uint version)
        {
            if ((ShaderDBVersion)version == ShaderDBVersion.NFSUnbound)
            {
                writer.Write(paramDbKeySerialized);
            }

            writer.WriteFixedSizedString(name, 32);
            if ((ShaderDBVersion)version != ShaderDBVersion.NFSUnbound)
                writer.Write(handle);
            writer.Write(index);
            if ((ShaderDBVersion)version == ShaderDBVersion.StarWarsSquadrons)
                writer.Write(sw1Unk1);
            writer.Write(textureType);
            writer.Write(flags);
            if ((ShaderDBVersion)version == ShaderDBVersion.StarWarsSquadrons)
                writer.Write(sw1Unk2);
            if ((ShaderDBVersion)version == ShaderDBVersion.NFSUnbound)
                writer.Write(unboundUnknown);
        }
    }

    public class ExternalBufferConstant
    {
        // 32 bytes long
        public string name { get; set; }
        // name hash
        public uint handle { get; set; }
        public ushort index { get; set; }
        public byte valueType { get; set; }
        public bool required { get; set; }

        public ExternalBufferConstant(NativeReader reader)
        {
            name = reader.ReadSizedString(32);
            handle = reader.ReadUInt();
            index = reader.ReadUShort();
            valueType = reader.ReadByte();
            required = reader.ReadBoolean();
        }

        public void Write(NativeWriter writer)
        {
            writer.WriteFixedSizedString(name, 32);
            writer.Write(handle);
            writer.Write(index);
            writer.Write(valueType);
            writer.Write(required);
        }
    }

    public class GenericShaderConstants
    {
        public uint size;
        public uint pad;
        public ulong valueConstantsOffset;
        public ulong textureConstantsOffset;
        public ulong externalValueConstantsOffset;
        public ulong externalTextureConstantsOffset;
        public ulong externalBufferConstantsOffset;
        public ulong samplerStatesOffset;
        public ulong unboundUnknown;
        public ushort constantCount;
        public ushort valueConstantStart;
        public byte valueConstantCount;
        public byte textureConstantCount;
        public byte externalValueConstantCount;
        public byte externalTextureConstantCount;
        public byte externalBufferConstantCount;
        public byte samplerStateCount;
        // vec4
        public List<dynamic> valueConstants = new List<dynamic>();
        public List<TextureConstant> textureConstants = new List<TextureConstant>();
        public List<ExternalValueConstant> externalValueConstants = new List<ExternalValueConstant>();
        public List<ExternalTextureConstant> externalTextureConstants = new List<ExternalTextureConstant>();
        public List<ExternalBufferConstant> externalBufferConstants = new List<ExternalBufferConstant>();
        public List<SamplerState> samplerStates = new List<SamplerState>();

        public GenericShaderConstants(NativeReader reader, uint version)
        {
            ulong origPos = (ulong)reader.Position;
            size = reader.ReadUInt();
            pad = reader.ReadUInt();

            valueConstantsOffset = reader.ReadULong();
            textureConstantsOffset = reader.ReadULong();
            externalValueConstantsOffset = reader.ReadULong();
            externalTextureConstantsOffset = reader.ReadULong();
            if ((ShaderDBVersion)version > ShaderDBVersion.NFSRivals || (ShaderDBVersion)version == ShaderDBVersion.DragonAgeInquisition)
                externalBufferConstantsOffset = reader.ReadULong();
            samplerStatesOffset = reader.ReadULong();

            if ((ShaderDBVersion)version == ShaderDBVersion.NFSUnbound)
                unboundUnknown = reader.ReadULong(); // seems to always be equal to the size variable

            constantCount = reader.ReadUShort();
            valueConstantStart = reader.ReadUShort();
            valueConstantCount = reader.ReadByte();
            textureConstantCount = reader.ReadByte();
            externalValueConstantCount = reader.ReadByte();
            externalTextureConstantCount = reader.ReadByte();
            if ((ShaderDBVersion)version > ShaderDBVersion.NFSRivals || (ShaderDBVersion)version == ShaderDBVersion.DragonAgeInquisition)
                externalBufferConstantCount = reader.ReadByte();
            samplerStateCount = reader.ReadByte();

            // get constant values
            reader.Position = (long)(origPos + valueConstantsOffset);
            for (int i = 0; i < valueConstantCount; ++i)
            {
                dynamic val = TypeLibrary.CreateObject("Vec4");
                val.x = reader.ReadFloat();
                val.y = reader.ReadFloat();
                val.z = reader.ReadFloat();
                val.w = reader.ReadFloat();
                valueConstants.Add(val);
            }

            // get constant textures
            reader.Position = (long)(origPos + textureConstantsOffset);
            for (int i = 0; i < textureConstantCount; ++i)
            {
                TextureConstant tex = new TextureConstant(reader, version);
                textureConstants.Add(tex);
            }

            // get external values
            reader.Position = (long)(origPos + externalValueConstantsOffset);
            for (int i = 0; i < externalValueConstantCount; ++i)
            {
                ExternalValueConstant ext = new ExternalValueConstant(reader, version);
                externalValueConstants.Add(ext);
            }

            // get external textures
            reader.Position = (long)(origPos + externalTextureConstantsOffset);
            for (int i = 0; i < externalTextureConstantCount; ++i)
            {
                ExternalTextureConstant ext = new ExternalTextureConstant(reader, version);
                externalTextureConstants.Add(ext);
            }

            // get external buffers
            if (version > 198 || (ShaderDBVersion)version == ShaderDBVersion.DragonAgeInquisition)
            {
                reader.Position = (long)(origPos + externalBufferConstantsOffset);
                for (int i = 0; i < externalBufferConstantCount; ++i)
                {
                    ExternalBufferConstant ext = new ExternalBufferConstant(reader);
                    externalBufferConstants.Add(ext);
                }
            }

            // get sampler states
            reader.Position = (long)(origPos + samplerStatesOffset);
            for (int i = 0; i < samplerStateCount; ++i)
            {
                SamplerState state = new SamplerState(reader, version);
                samplerStates.Add(state);
            }

            reader.Position = (long)(origPos + size);
        }

        public void Write(NativeWriter writer, uint version)
        {
            ulong origPos = (ulong)writer.Position;
            writer.Write(size);
            writer.Write(pad);

            writer.Write(valueConstantsOffset);
            writer.Write(textureConstantsOffset);
            writer.Write(externalValueConstantsOffset);
            writer.Write(externalTextureConstantsOffset);
            if ((ShaderDBVersion)version > ShaderDBVersion.NFSRivals || (ShaderDBVersion)version == ShaderDBVersion.DragonAgeInquisition)
                writer.Write(externalBufferConstantsOffset);
            writer.Write(samplerStatesOffset);

            if ((ShaderDBVersion)version == ShaderDBVersion.NFSUnbound)
                writer.Write(unboundUnknown);

            writer.Write(constantCount);
            writer.Write(valueConstantStart);
            writer.Write(valueConstantCount);
            writer.Write(textureConstantCount);
            writer.Write(externalValueConstantCount);
            writer.Write(externalTextureConstantCount);
            if ((ShaderDBVersion)version > ShaderDBVersion.NFSRivals || (ShaderDBVersion)version == ShaderDBVersion.DragonAgeInquisition)
                writer.Write(externalBufferConstantCount);
            writer.Write(samplerStateCount);

            writer.Position = (long)(origPos + valueConstantsOffset);
            foreach (dynamic value in valueConstants)
            {
                writer.Write(value.x);
                writer.Write(value.y);
                writer.Write(value.z);
                writer.Write(value.w);
            }

            writer.Position = (long)(origPos + textureConstantsOffset);
            foreach (TextureConstant tex in textureConstants)
            {
                tex.Write(writer, version);
            }

            writer.Position = (long)(origPos + externalValueConstantsOffset);
            foreach (ExternalValueConstant ext in externalValueConstants)
            {
                ext.Write(writer, version);
            }

            writer.Position = (long)(origPos + externalTextureConstantsOffset);
            foreach (ExternalTextureConstant ext in externalTextureConstants)
            {
                ext.Write(writer, version);
            }

            if (version > 198 || (ShaderDBVersion)version == ShaderDBVersion.DragonAgeInquisition)
            {
                writer.Position = (long)(origPos + externalBufferConstantsOffset);
                foreach (ExternalBufferConstant ext in externalBufferConstants)
                {
                    ext.Write(writer);
                }
            }

            writer.Position = (long)(origPos + samplerStatesOffset);
            foreach (SamplerState state in samplerStates)
            {
                state.Write(writer, version);
            }

            writer.Position = (long)(origPos + size);
        }
    }
}
