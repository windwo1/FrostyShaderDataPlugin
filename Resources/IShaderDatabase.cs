using Frosty.Core;
using FrostySdk;
using FrostySdk.IO;
using FrostySdk.Managers;
using FrostySdk.Resources;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Input;

namespace ShaderDataPlugin.Resources
{
    public class ShaderDbShaderMapEntry
    {
        public uint Key => m_key;
        public byte ShaderType => m_shaderType;
        public List<uint> SolutionIndices => m_solutionIndices;

        private uint m_dbVersion;

        private uint m_key;
        private byte m_shaderType;
        private byte[] m_unknownData;
        private int m_streamableTexturesCount;
        private byte[] m_streamableTextures;
        private int m_streamableExternalTexturesCount;
        private byte[] m_streamableExternalTextures;
        private uint m_unboundUnknown;
        private List<uint> m_solutionIndices = new List<uint>();

        public void Read(NativeReader reader, ResAssetEntry entry, uint version)
        {
            m_dbVersion = version;

            m_key = reader.ReadUInt();
            // maps to SurfaceShaderType
            if (m_dbVersion != (int)ShaderDBVersion.MassEffectAndromeda && m_dbVersion != (int)ShaderDBVersion.BattlefieldV)
                m_shaderType = (byte)reader.ReadUInt();
            else
                m_shaderType = reader.ReadByte();

            // unknown data
            switch ((ShaderDBVersion)m_dbVersion)
            {
                case ShaderDBVersion.Battlefield4:
                case ShaderDBVersion.DragonAgeInquisition:
                case ShaderDBVersion.PvZGardenWarfare1:
                case ShaderDBVersion.NFSRivals:
                case ShaderDBVersion.NFS2015_PvZGardenWarfare2:
                case ShaderDBVersion.StarWarsBattlefront1:
                case ShaderDBVersion.NFSPayback_MECatalyst:
                case ShaderDBVersion.Battlefield1:
                    // Certain games have 4 more bytes in whatever this data is
                    if (ProfilesLibrary.DataVersion == (int)ProfileVersion.NeedForSpeed || m_dbVersion == (int)ShaderDBVersion.StarWarsBattlefront1)
                        m_unknownData = reader.ReadBytes(40);
                    else
                        m_unknownData = reader.ReadBytes(36);
                    break;
                case ShaderDBVersion.BattlefieldV:
                    m_unknownData = reader.ReadBytes(39);
                    break;
                case ShaderDBVersion.StarWarsBattlefront2Alpha:
                case ShaderDBVersion.MassEffectAndromeda:
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.StarWarsSquadrons:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                    m_unknownData = reader.ReadBytes(104);
                    break;
                case ShaderDBVersion.NFSUnbound:
                    m_unknownData = reader.ReadBytes(284);
                    break;
                default:
                    break;
            }

            m_streamableTexturesCount = reader.ReadInt();
            // streamableTextures
            switch ((ShaderDBVersion)m_dbVersion)
            {
                case ShaderDBVersion.DragonAgeInquisition:
                case ShaderDBVersion.MassEffectAndromeda:
                    // - (4 bytes) nameHash, uint
                    // - (4 bytes) coordType, maps to ShaderTextureCoordType
                    // - (4 bytes) vertexUsage, maps to VertexElementUsage
                    // - (4 bytes) textureTilesPerCoord, float
                    // - (1 byte)  unknown
                    m_streamableTextures = reader.ReadBytes(m_streamableTexturesCount * 17);
                    break;
                default:
                    // - (4 bytes) nameHash, uint
                    // - (4 bytes) coordType, maps to ShaderTextureCoordType
                    // - (4 bytes) vertexUsage, maps to VertexElementUsage
                    // - (4 bytes) textureTilesPerCoord, float
                    m_streamableTextures = reader.ReadBytes(m_streamableTexturesCount * 16);
                    break;
            }

            m_streamableExternalTexturesCount = reader.ReadInt();
            // streamableExternalTextures
            switch ((ShaderDBVersion)m_dbVersion)
            {
                case ShaderDBVersion.DragonAgeInquisition:
                case ShaderDBVersion.MassEffectAndromeda:
                    // - (4 bytes) nameHash, uint
                    // - (4 bytes) textureHandle, uint
                    // - (4 bytes) coordType, maps to ShaderTextureCoordType
                    // - (4 bytes) vertexUsage, maps to VertexElementUsage
                    // - (4 bytes) textureTilesPerCoord, float
                    // - (1 byte)  unknown
                    m_streamableExternalTextures = reader.ReadBytes(m_streamableExternalTexturesCount * 21);
                    break;
                case ShaderDBVersion.NFSUnbound:
                    // - (4 bytes) nameHash, uint
                    // - (4 bytes) textureHandle, uint
                    // - (4 bytes) unknown
                    // - (4 bytes) unknown
                    // - (4 bytes) coordType, maps to ShaderTextureCoordType
                    // - (4 bytes) vertexUsage, maps to VertexElementUsage
                    // - (4 bytes) textureTilesPerCoord, float
                    m_streamableExternalTextures = reader.ReadBytes(m_streamableExternalTexturesCount * 28);
                    break;
                default:
                    // - (4 bytes) nameHash, uint
                    // - (4 bytes) textureHandle, uint
                    // - (4 bytes) coordType, maps to ShaderTextureCoordType
                    // - (4 bytes) vertexUsage, maps to VertexElementUsage
                    // - (4 bytes) textureTilesPerCoord, float
                    m_streamableExternalTextures = reader.ReadBytes(m_streamableExternalTexturesCount * 20);
                    break;
            }

            // unknown data, seems to always be zero
            if (m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                m_unboundUnknown = reader.ReadUInt();

            int count = reader.ReadInt();
            for (int j = 0; j < count; j++)
            {
                // FB2013 games store these indices as uint16 values
                if (m_dbVersion <= (int)ShaderDBVersion.NFSRivals)
                    m_solutionIndices.Add(reader.ReadUShort());
                else
                {
                    try
                    {
                        m_solutionIndices.Add(reader.ReadUInt());
                    }
                    catch
                    {
                        throw new Exception($"Encountered error in database: {entry.Name}");
                    }
                }
            }
        }

        public void Write(NativeWriter writer)
        {
            writer.Write(m_key);
            if (m_dbVersion != (int)ShaderDBVersion.MassEffectAndromeda && m_dbVersion != (int)ShaderDBVersion.BattlefieldV)
                writer.Write((uint)m_shaderType);
            else
                writer.Write(m_shaderType);

            writer.Write(m_unknownData);

            writer.Write(m_streamableTexturesCount);
            writer.Write(m_streamableTextures);
            writer.Write(m_streamableExternalTexturesCount);
            writer.Write(m_streamableExternalTextures);

            if (m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                writer.Write(m_unboundUnknown);

            writer.Write(m_solutionIndices.Count);
            foreach (uint i in m_solutionIndices)
            {
                if (m_dbVersion <= (int)ShaderDBVersion.NFSRivals)
                    writer.Write((ushort)i);
                else
                    writer.Write(i);
            }
        }
    }

    public class ShaderDbGeometryDeclaration
    {
        public int NumStreams
        {
            get
            {
                if (m_dbVersion == (int)ShaderDBVersion.StarWarsBattlefront1)
                {
                    return 6;
                }
                else if (m_dbVersion >= (int)ShaderDBVersion.StarWarsBattlefront2Alpha)
                {
                    if (m_dbVersion == (int)ShaderDBVersion.MassEffectAndromeda
                    || m_dbVersion == (int)ShaderDBVersion.Battlefield1
                    || m_dbVersion == (int)ShaderDBVersion.BattlefieldV
                    || ProfilesLibrary.DataVersion == (int)ProfileVersion.MirrorsEdgeCatalyst)
                        return 8;
                    else
                        return 16;
                }
                else
                {
                    return 4;
                }
            }
        }

        public uint Hash => m_hash;
        public uint ElementCount => m_elementCount;
        public byte StreamCount => m_streamCount;
        public List<VertexElementBase> VertexElements => m_vertexElements;

        private uint m_dbVersion;

        private uint m_hash;
        private byte[] m_elements;
        private byte[] m_streams;
        private uint m_elementCount;
        private byte m_streamCount;
        private ushort m_unknown;
        private byte[] m_padding;

        private List<VertexElementBase> m_vertexElements = new List<VertexElementBase>();

        public void Read(NativeReader reader, uint version, int index)
        {
            m_dbVersion = version;

            if (m_dbVersion == (int)ShaderDBVersion.StarWarsSquadrons || m_dbVersion < (int)ShaderDBVersion.Anthem)
            {
                m_hash = reader.ReadUInt();

                // skip over the elements and streams and store the offset before both so we can grab their counts and return to them later
                long elementsOffset = reader.Position;
                m_elements = reader.ReadBytes(64); // struct is 4 bytes, and the array has 16 elements
                long streamsOffset = reader.Position;
                m_streams = reader.ReadBytes(2 * NumStreams); // 2 byte struct

                m_elementCount = reader.ReadByte();
                m_streamCount = reader.ReadByte();
                m_unknown = reader.ReadUShort();
                long endOffset = reader.Position;

                // read streams first so we can look them up in a list when reading the elements
                reader.Position = streamsOffset;
                List<VertexElement_Old.VertexStream> streams = new List<VertexElement_Old.VertexStream>();
                // streamCount is unreliable because for some reason it doesn't always give the true number of streams
                // so instead we can fall back to NumStreams and discard any null streams (when stride and classification are zero)
                for (int streamIt = 0; streamIt < NumStreams; ++streamIt)
                {
                    VertexElement_Old.VertexStream stream = new VertexElement_Old.VertexStream();
                    stream.stride = reader.ReadByte();
                    stream.classification = reader.ReadByte();
                    // the vertex stride can never be zero or else the vertex stream wouldn't be able to advance, so we can use this to discard null streams
                    if (stream.stride != 0)
                        streams.Add(stream);
                }

                reader.Position = elementsOffset;
                for (int elemIt = 0; elemIt < m_elementCount; ++elemIt)
                {
                    VertexElement_Old element = new VertexElement_Old();
                    element.usage = reader.ReadByte();
                    element.format = reader.ReadByte();
                    element.offset = reader.ReadByte();
                    element.streamIndex = reader.ReadByte();
                    element.Stream = streams[element.streamIndex];
                    m_vertexElements.Add(element);
                }

                // return to the end position
                reader.Position = endOffset;
            }
            else
            {
                // newer games don't have a separate streams array and the vertex element struct is slightly different
                // there also isn't an element hash so the vertex element lookup is handled differently

                m_hash = (uint)index;

                m_elementCount = reader.ReadUInt();
                for (int elemIt = 0; elemIt < m_elementCount; ++elemIt)
                {
                    VertexElement_New element = new VertexElement_New();
                    element.format = reader.ReadByte();
                    element.classification = reader.ReadByte();
                    element.offset = reader.ReadByte();
                    element.streamIndex = reader.ReadByte();
                    m_vertexElements.Add(element);
                }

                // skip the rest of the elements since they're empty and don't need to be stored
                m_padding = reader.ReadBytes((int)(64 - (m_elementCount * 4)));
            }
        }

        public void Write(NativeWriter writer)
        {
            if (m_dbVersion == (int)ShaderDBVersion.StarWarsSquadrons || m_dbVersion < (int)ShaderDBVersion.Anthem)
            {
                writer.Write(m_hash);
                writer.Write(m_elements);
                writer.Write(m_streams);
                writer.Write((byte)m_elementCount);
                writer.Write(m_streamCount);
                writer.Write(m_unknown);
            }
            else
            {
                writer.Write(m_elementCount);
                foreach (VertexElement_New element in m_vertexElements)
                {
                    writer.Write(element.format);
                    writer.Write(element.classification);
                    writer.Write(element.offset);
                    writer.Write(element.streamIndex);
                }
                writer.Write(m_padding);
            }
        }
    }

    public class ShaderDbRenderPath
    {
        public uint DbSize => m_dbSize;
        public uint DbVersion => m_dbVersion;
        public uint RenderPath => m_renderPath;
        public uint QualityLevel => m_qualityLevel;
        public uint Path => m_path;
        public List<GenericShaderConstants> ShaderConstants => m_shaderConstants;
        public List<ConstantFunctionBlock> ConstantFunctionBlocks => m_constantFunctionBlocks;
        public List<TextureFunctionBlock> TextureFunctionBlocks => m_textureFunctionBlocks;
        public List<BufferFunctionBlock> BufferFunctionBlocks => m_bufferFunctionBlocks;
        public List<VertexShaderPermutation> VSPermutations => m_vsPermutations;
        public List<PixelShaderPermutation> PSPermutations => m_psPermutations;
        public List<GeometryShaderPermutation> GeometryShaderPermutations => m_geometryShaderPermutations;
        public List<HullShaderPermutation> HullShaderPermutations => m_hullShaderPermutations;
        public List<DomainShaderPermutation> DomainShaderPermutations => m_domainShaderPermutations;
        public List<ShaderSolution> Solutions => m_solutions;
        public List<ShaderSolutionState> SolutionStates => m_solutionStates;
        public List<ShaderDbGeometryDeclaration> GeometryDeclarations => m_geometryDeclarations;
        public List<uint> GeomDeclLookupList => m_geomDeclLookupList;
        public List<ShaderDbShaderMapEntry> ShaderMapEntries => m_shaderMapEntries;

        private uint m_dbSize;
        private uint m_dbVersion;

        private uint m_renderPath;
        private uint m_qualityLevel;
        private uint m_path;

        private uint m_shaderConstantsSize;
        private uint m_constantFunctionBlocksSize;
        private uint m_textureFunctionBlocksSize;
        private uint m_bufferFunctionBlocksSize;

        private List<GenericShaderConstants> m_shaderConstants = new List<GenericShaderConstants>();
        private List<ConstantFunctionBlock> m_constantFunctionBlocks = new List<ConstantFunctionBlock>();
        private List<TextureFunctionBlock> m_textureFunctionBlocks = new List<TextureFunctionBlock>();
        private List<BufferFunctionBlock> m_bufferFunctionBlocks = new List<BufferFunctionBlock>();

        private List<VertexShaderPermutation> m_vsPermutations = new List<VertexShaderPermutation>();
        private List<PixelShaderPermutation> m_psPermutations = new List<PixelShaderPermutation>();
        private List<GeometryShaderPermutation> m_geometryShaderPermutations = new List<GeometryShaderPermutation>();
        private List<HullShaderPermutation> m_hullShaderPermutations = new List<HullShaderPermutation>();
        private List<DomainShaderPermutation> m_domainShaderPermutations = new List<DomainShaderPermutation>();

        private List<ShaderSolution> m_solutions = new List<ShaderSolution>();
        private List<ShaderSolutionState> m_solutionStates = new List<ShaderSolutionState>();
        private List<ShaderDbGeometryDeclaration> m_geometryDeclarations = new List<ShaderDbGeometryDeclaration>();
        private List<uint> m_geomDeclLookupList = new List<uint>();
        private List<ShaderDbShaderMapEntry> m_shaderMapEntries = new List<ShaderDbShaderMapEntry>();

        private byte m_bfvUnknown;
        private uint m_unboundUnknown;
        private List<AnthemUnkStruct> m_anthemUnknownVSStruct = new List<AnthemUnkStruct>();
        private List<AnthemUnkStruct> m_anthemUnknownPSStruct = new List<AnthemUnkStruct>();
        private List<AnthemUnkStruct> m_anthemUnknownGSStruct = new List<AnthemUnkStruct>();
        private List<AnthemUnkStruct> m_anthemUnknownHSStruct = new List<AnthemUnkStruct>();
        private List<AnthemUnkStruct> m_anthemUnknownDSStruct = new List<AnthemUnkStruct>();
        private List<AnthemUnkStruct1> m_anthemUnknownDSStruct1 = new List<AnthemUnkStruct1>();
        private List<BFVUnkShaderPermutation> m_bfvUnknownStruct1 = new List<BFVUnkShaderPermutation>();
        private List<BFVUnkShaderPermutation1> m_bfvUnknownStruct2 = new List<BFVUnkShaderPermutation1>();
        private List<BFVUnkShaderPermutation1> m_bfvUnknownStruct3 = new List<BFVUnkShaderPermutation1>();
        private byte[] m_unboundUnknownArray;
        private uint m_unboundUnknown1;

        public bool Read(NativeReader reader, ResAssetEntry entry, uint metaSize, uint metaVersion)
        {
            // get render path header data
            m_renderPath = reader.ReadUInt();
            if (ProfilesLibrary.DataVersion == (int)ProfileVersion.Anthem)
            {
                m_dbSize = metaSize;
                m_dbVersion = metaVersion;
                m_qualityLevel = reader.ReadUInt();
            }
            else
            {
                m_dbSize = reader.ReadUInt();
                m_dbVersion = reader.ReadUInt();
                m_path = reader.ReadUInt();
                m_qualityLevel = reader.ReadUInt();
                // BFV unknown byte
                if (m_dbVersion == (int)ShaderDBVersion.BattlefieldV)
                    m_bfvUnknown = reader.ReadByte();
                // Unbound unknown uint
                if (m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                    m_unboundUnknown = reader.ReadUInt(); // seems to always be 1
            }

            switch ((ShaderDBVersion)m_dbVersion)
            {
                case ShaderDBVersion.Battlefield4:
                case ShaderDBVersion.DragonAgeInquisition:
                case ShaderDBVersion.PvZGardenWarfare1:
                case ShaderDBVersion.NFSRivals:
                case ShaderDBVersion.NFS2015_PvZGardenWarfare2:
                case ShaderDBVersion.StarWarsBattlefront1:
                case ShaderDBVersion.StarWarsBattlefront2Alpha:
                case ShaderDBVersion.NFSPayback_MECatalyst:
                case ShaderDBVersion.MassEffectAndromeda:
                case ShaderDBVersion.Battlefield1:
                case ShaderDBVersion.BattlefieldV:
                case ShaderDBVersion.Anthem:
                case ShaderDBVersion.PvZBattleForNeighborville:
                case ShaderDBVersion.NFSHeat:
                case ShaderDBVersion.NFSUnbound:
                    break;
                default:
                    return false;
            }

            if (m_dbVersion == (int)ShaderDBVersion.Anthem || m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                m_shaderConstantsSize = reader.ReadUInt();
            // get constants for this database
            uint shaderConstantsCount = reader.ReadUInt();
            for (int i = 0; i < shaderConstantsCount; ++i)
                m_shaderConstants.Add(new GenericShaderConstants(reader, m_dbVersion));

            if (m_dbVersion == (int)ShaderDBVersion.Anthem || m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                m_constantFunctionBlocksSize = reader.ReadUInt();
            uint constantFunctionBlocksCount = reader.ReadUInt();
            // get constant function blocks
            for (int i = 0; i < constantFunctionBlocksCount; ++i)
                m_constantFunctionBlocks.Add(new ConstantFunctionBlock(reader, m_dbVersion));

            // texture function blocks size
            if (m_dbVersion == (int)ShaderDBVersion.Anthem || m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                m_textureFunctionBlocksSize = reader.ReadUInt();
            uint textureFunctionBlocksCount = reader.ReadUInt();
            // get texture function blocks
            for (int i = 0; i < textureFunctionBlocksCount; ++i)
                m_textureFunctionBlocks.Add(new TextureFunctionBlock(reader));

            // FB2013 games (BF4, PvZ GW1, NFS Rivals, etc.) don't have buffer function blocks
            if (m_dbVersion > (int)ShaderDBVersion.NFSRivals)
            {
                // buffer function blocks size
                if (m_dbVersion == (int)ShaderDBVersion.Anthem || m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                    m_bufferFunctionBlocksSize = reader.ReadUInt();
                uint bufferFunctionBlocksCount = reader.ReadUInt();
                // get buffer function blocks
                for (int i = 0; i < bufferFunctionBlocksCount; ++i)
                    m_bufferFunctionBlocks.Add(new BufferFunctionBlock(reader));
            }

            //
            // read all shader permutations
            // Anthem has an extra array of structs after each permutation array
            //

            // get vertex shader permutations
            uint vertexShaderPermutationCount = reader.ReadUInt();
            for (int i = 0; i < vertexShaderPermutationCount; ++i)
                m_vsPermutations.Add(new VertexShaderPermutation(reader, entry.Name, m_dbVersion));

            if (m_dbVersion == (int)ShaderDBVersion.Anthem)
            {
                uint count = reader.ReadUInt();
                for (int i = 0; i < count; ++i)
                    m_anthemUnknownVSStruct.Add(new AnthemUnkStruct(reader));
            }

            // get pixel shader permutations
            uint pixelShaderPermutationCount = reader.ReadUInt();
            for (int i = 0; i < pixelShaderPermutationCount; ++i)
                m_psPermutations.Add(new PixelShaderPermutation(reader, entry.Name, m_dbVersion));

            if (m_dbVersion == (int)ShaderDBVersion.Anthem)
            {
                uint count = reader.ReadUInt();
                for (int i = 0; i < count; ++i)
                    m_anthemUnknownPSStruct.Add(new AnthemUnkStruct(reader));
            }

            // read geometry shader permutations
            uint geometryShaderPermutationCount = reader.ReadUInt();
            for (int i = 0; i < geometryShaderPermutationCount; ++i)
                m_geometryShaderPermutations.Add(new GeometryShaderPermutation(reader));

            if (m_dbVersion == (int)ShaderDBVersion.Anthem)
            {
                uint count = reader.ReadUInt();
                for (int i = 0; i < count; ++i)
                    m_anthemUnknownGSStruct.Add(new AnthemUnkStruct(reader));
            }

            // read hull shader permutations
            uint hullShaderPermutationCount = reader.ReadUInt();
            for (int i = 0; i < hullShaderPermutationCount; ++i)
                m_hullShaderPermutations.Add(new HullShaderPermutation(reader, entry.Name, m_dbVersion));

            if (m_dbVersion == (int)ShaderDBVersion.Anthem)
            {
                uint count = reader.ReadUInt();
                for (int i = 0; i < count; ++i)
                    m_anthemUnknownHSStruct.Add(new AnthemUnkStruct(reader));
            }

            // get domain shader permutations
            uint domainShaderPermutationCount = reader.ReadUInt();
            for (int i = 0; i < domainShaderPermutationCount; ++i)
                m_domainShaderPermutations.Add(new DomainShaderPermutation(reader, entry.Name, m_dbVersion));

            if (m_dbVersion == (int)ShaderDBVersion.Anthem)
            {
                uint count = reader.ReadUInt();
                for (int i = 0; i < count; ++i)
                    m_anthemUnknownDSStruct.Add(new AnthemUnkStruct(reader));

                count = reader.ReadUInt();
                for (int i = 0; i < count; ++i)
                    m_anthemUnknownDSStruct1.Add(new AnthemUnkStruct1(reader));
            }

            // BFV has 3 new arrays of shader permutations, not sure what they're for
            if (m_dbVersion == (int)ShaderDBVersion.BattlefieldV)
            {
                uint count = reader.ReadUInt();
                for (int i = 0; i < count; ++i)
                    m_bfvUnknownStruct1.Add(new BFVUnkShaderPermutation(reader, entry.Name, m_dbVersion));

                // these next 2 permutation arrays contain DXIL data
                count = reader.ReadUInt();
                for (int i = 0; i < count; ++i)
                    m_bfvUnknownStruct2.Add(new BFVUnkShaderPermutation1(reader, entry.Name, m_dbVersion));

                count = reader.ReadUInt();
                for (int i = 0; i < count; ++i)
                    m_bfvUnknownStruct3.Add(new BFVUnkShaderPermutation1(reader, entry.Name, m_dbVersion));
            }

            // Unbound unknown 12 bytes
            if (m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
            {
                m_unboundUnknownArray = reader.ReadBytes(12);
            }

            // get shader solutions
            uint solutionCount = reader.ReadUInt();
            for (int i = 0; i < solutionCount; ++i)
                m_solutions.Add(new ShaderSolution(reader, m_dbVersion));

            // get shader state solutions
            uint stateCount = reader.ReadUInt();
            for (int i = 0; i < stateCount; ++i)
            {
                ShaderSolutionState state = new ShaderSolutionState(reader);
                m_solutionStates.Add(state);

                // since newer games don't look up vertex elements with this hash, we can skip adding them to the list
                if (m_dbVersion < (int)ShaderDBVersion.Anthem)
                    m_geomDeclLookupList.Add(state.geometryDeclarationHash);
            }

            uint geometryDeclarationsCount = reader.ReadUInt();
            // get geometry declarations
            for (int i = 0; i < geometryDeclarationsCount; ++i)
            {
                ShaderDbGeometryDeclaration decl = new ShaderDbGeometryDeclaration();
                decl.Read(reader, m_dbVersion, i);

                m_geometryDeclarations.Add(decl);
            }

            // database versions >229 all have a list of indices that map to the geometry declaration that a shader uses
            if (m_dbVersion > (int)ShaderDBVersion.BattlefieldV)
            {
                uint count = reader.ReadUInt();
                for (int i = 0; i < count; ++i)
                    m_geomDeclLookupList.Add(reader.ReadUInt());
            }

            if (m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
            {
                m_unboundUnknown1 = reader.ReadUInt();
            }

            uint shaderCount = reader.ReadUInt();
            // get shader map
            for (int i = 0; i < shaderCount; ++i)
            {
                ShaderDbShaderMapEntry shaderMapEntry = new ShaderDbShaderMapEntry();
                shaderMapEntry.Read(reader, entry, m_dbVersion);

                m_shaderMapEntries.Add(shaderMapEntry);
            }

            return true;
        }

        public void Write(NativeWriter writer)
        {
            writer.Write(m_renderPath);
            long sizePos = writer.Position;
            if (m_dbVersion == (int)ShaderDBVersion.Anthem)
            {
                writer.Write(m_qualityLevel);
            }
            else
            {
                writer.Write(0u);
                writer.Write(m_dbVersion);
                writer.Write(m_path);
                writer.Write(m_qualityLevel);
                if (m_dbVersion == (int)ShaderDBVersion.BattlefieldV)
                    writer.Write(m_bfvUnknown);
                if (m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                    writer.Write(m_unboundUnknown);
            }

            void WriteSize(NativeWriter writer, long startPos)
            {
                if (m_dbVersion == (int)ShaderDBVersion.Anthem || m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                {
                    long currentPos = writer.Position;
                    writer.Position = startPos - 4;
                    writer.Write((uint)(currentPos - startPos));
                    writer.Position = currentPos;
                }
            }

            if (m_dbVersion == (int)ShaderDBVersion.Anthem || m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                writer.Write(0u);
            long shaderConstantsStartPos = writer.Position;
            writer.Write((uint)m_shaderConstants.Count);
            foreach (GenericShaderConstants shaderConstants in m_shaderConstants)
                shaderConstants.Write(writer, m_dbVersion);
            WriteSize(writer, shaderConstantsStartPos);

            if (m_dbVersion == (int)ShaderDBVersion.Anthem || m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                writer.Write(0u);
            long constantFunctionsStartPos = writer.Position;
            writer.Write((uint)m_constantFunctionBlocks.Count);
            foreach (ConstantFunctionBlock constantFunction in m_constantFunctionBlocks)
                constantFunction.Write(writer, m_dbVersion);
            WriteSize(writer, constantFunctionsStartPos);

            if (m_dbVersion == (int)ShaderDBVersion.Anthem || m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                writer.Write(0u);
            long textureFunctionsStartPos = writer.Position;
            writer.Write((uint)m_textureFunctionBlocks.Count);
            foreach (TextureFunctionBlock textureFunction in m_textureFunctionBlocks)
                textureFunction.Write(writer);
            WriteSize(writer, textureFunctionsStartPos);

            if (m_dbVersion > (int)ShaderDBVersion.NFSRivals)
            {
                if (m_dbVersion == (int)ShaderDBVersion.Anthem || m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
                    writer.Write(0u);
                long bufferFunctionsStartPos = writer.Position;
                writer.Write((uint)m_bufferFunctionBlocks.Count);
                foreach (BufferFunctionBlock bufferFunction in m_bufferFunctionBlocks)
                    bufferFunction.Write(writer);
                WriteSize(writer, bufferFunctionsStartPos);
            }

            writer.Write((uint)m_vsPermutations.Count);
            foreach (VertexShaderPermutation vsPermutation in m_vsPermutations)
                vsPermutation.Write(writer, m_dbVersion);

            if (m_dbVersion == (int)ShaderDBVersion.Anthem)
            {
                writer.Write((uint)m_anthemUnknownVSStruct.Count);
                foreach (AnthemUnkStruct unk in m_anthemUnknownVSStruct)
                    unk.Write(writer);
            }

            writer.Write((uint)m_psPermutations.Count);
            foreach (PixelShaderPermutation psPermuation in m_psPermutations)
                psPermuation.Write(writer, m_dbVersion);

            if (m_dbVersion == (int)ShaderDBVersion.Anthem)
            {
                writer.Write((uint)m_anthemUnknownPSStruct.Count);
                foreach (AnthemUnkStruct unk in m_anthemUnknownPSStruct)
                    unk.Write(writer);
            }

            writer.Write((uint)m_geometryShaderPermutations.Count);
            foreach (GeometryShaderPermutation gsPermutation in m_geometryShaderPermutations)
                gsPermutation.Write(writer);

            if (m_dbVersion == (int)ShaderDBVersion.Anthem)
            {
                writer.Write((uint)m_anthemUnknownGSStruct.Count);
                foreach (AnthemUnkStruct unk in m_anthemUnknownGSStruct)
                    unk.Write(writer);
            }

            writer.Write((uint)m_hullShaderPermutations.Count);
            foreach (HullShaderPermutation hsPermutation in m_hullShaderPermutations)
                hsPermutation.Write(writer, m_dbVersion);

            if (m_dbVersion == (int)ShaderDBVersion.Anthem)
            {
                writer.Write((uint)m_anthemUnknownHSStruct.Count);
                foreach (AnthemUnkStruct unk in m_anthemUnknownHSStruct)
                    unk.Write(writer);
            }

            writer.Write((uint)m_domainShaderPermutations.Count);
            foreach (DomainShaderPermutation dsPermutation in m_domainShaderPermutations)
                dsPermutation.Write(writer, m_dbVersion);

            if (m_dbVersion == (int)ShaderDBVersion.Anthem)
            {
                writer.Write((uint)m_anthemUnknownDSStruct.Count);
                foreach (AnthemUnkStruct unk in m_anthemUnknownDSStruct)
                    unk.Write(writer);

                writer.Write((uint)m_anthemUnknownDSStruct1.Count);
                foreach (AnthemUnkStruct1 unk in m_anthemUnknownDSStruct1)
                    unk.Write(writer);
            }

            if (m_dbVersion == (int)ShaderDBVersion.BattlefieldV)
            {
                writer.Write((uint)m_bfvUnknownStruct1.Count);
                foreach (BFVUnkShaderPermutation unk in m_bfvUnknownStruct1)
                    unk.Write(writer, m_dbVersion);

                writer.Write((uint)m_bfvUnknownStruct2.Count);
                foreach (BFVUnkShaderPermutation1 unk in m_bfvUnknownStruct2)
                    unk.Write(writer, m_dbVersion);

                writer.Write((uint)m_bfvUnknownStruct3.Count);
                foreach (BFVUnkShaderPermutation1 unk in m_bfvUnknownStruct3)
                    unk.Write(writer, m_dbVersion);
            }

            if (m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
            {
                writer.Write(m_unboundUnknownArray);
            }

            writer.Write((uint)m_solutions.Count);
            foreach (ShaderSolution solution in m_solutions)
                solution.Write(writer, m_dbVersion);

            writer.Write((uint)m_solutionStates.Count);
            foreach (ShaderSolutionState state in m_solutionStates)
                state.Write(writer);

            writer.Write((uint)m_geometryDeclarations.Count);
            foreach (ShaderDbGeometryDeclaration decl in m_geometryDeclarations)
                decl.Write(writer);

            if (m_dbVersion > (int)ShaderDBVersion.BattlefieldV)
            {
                writer.Write((uint)m_geomDeclLookupList.Count);
                foreach (uint i in m_geomDeclLookupList)
                    writer.Write(i);
            }

            if (m_dbVersion == (int)ShaderDBVersion.NFSUnbound)
            {
                writer.Write(m_unboundUnknown1);
            }

            writer.Write((uint)m_shaderMapEntries.Count);
            foreach (ShaderDbShaderMapEntry entry in m_shaderMapEntries)
                entry.Write(writer);

            if (m_dbVersion != (int)ShaderDBVersion.Anthem)
            {
                long endPos = writer.Position;
                writer.Position = sizePos;
                writer.Write((uint)(endPos - sizePos - 4));
                writer.Position = endPos;
            }
        }
    }

    public class IShaderDatabase : Resource
    {
        public bool Loaded { get; private set; }
        public List<ShaderDbRenderPath> RenderPaths => m_renderPaths;

        public Dictionary<uint, List<RenderPath>> ShaderMap = new Dictionary<uint, List<RenderPath>>();

        // only from Anthem's res meta
        private uint m_dbSize;
        private uint m_dbVersion;
        private uint m_anthemUnknown;

        private List<ShaderDbRenderPath> m_renderPaths = new List<ShaderDbRenderPath>();

        public override void Read(NativeReader reader, AssetManager am, ResAssetEntry entry, ModifiedResource modifiedData)
        {
            base.Read(reader, am, entry, modifiedData);

            bool failed = false;

            uint numRenderPaths;

            // Anthem uses the res meta as the database header
            // and this is just the beginning of many Anthem exclusive changes...
            if (ProfilesLibrary.DataVersion == (int)ProfileVersion.Anthem)
            {
                using (NativeReader metaReader = new NativeReader(new MemoryStream(resMeta)))
                {
                    numRenderPaths = metaReader.ReadUInt();
                    m_anthemUnknown = metaReader.ReadUInt();
                    m_dbSize = metaReader.ReadUInt();
                    m_dbVersion = metaReader.ReadUInt();
                }
            }
            else
            {
                numRenderPaths = reader.ReadUInt();
            }

            for (int pathIt = 0; pathIt < numRenderPaths; ++pathIt)
            {
                ShaderDbRenderPath path = new ShaderDbRenderPath();
                if (!path.Read(reader, entry, m_dbSize, m_dbVersion))
                {
                    Loaded = false;
                    App.Logger.Log($"Shader database version {m_dbVersion} is not supported at this time");
                    return;
                }

                m_dbSize = path.DbSize;
                m_dbVersion = path.DbVersion;

                // build shader map
                try
                {
                    Dictionary<uint, List<VertexElementBase>> geomDecls = new Dictionary<uint, List<VertexElementBase>>();
                    foreach (ShaderDbGeometryDeclaration decl in path.GeometryDeclarations)
                    {
                        geomDecls.Add(decl.Hash, decl.VertexElements);
                    }

                    foreach (ShaderDbShaderMapEntry shaderMapEntry in path.ShaderMapEntries)
                    {
                        if (!ShaderMap.ContainsKey(shaderMapEntry.Key))
                        {
                            List<RenderPath> paths = new List<RenderPath>();
                            ShaderMap.Add(shaderMapEntry.Key, paths);
                        }
                        string pathName = TypeLibrary.GetType("ShaderRenderPath").GetEnumName(path.RenderPath);

                        List<PermutationPair> permutationPairs;

                        var match = ShaderMap[shaderMapEntry.Key].Find(x => x.RenderPathName == pathName);
                        if (match != null)
                        {
                            permutationPairs = match.PermutationPairs;
                            match.shaderType = shaderMapEntry.ShaderType;
                        }
                        else
                        {
                            RenderPath renderPath = new RenderPath() { RenderPathName = pathName };
                            ShaderMap[shaderMapEntry.Key].Add(renderPath);
                            permutationPairs = renderPath.PermutationPairs;
                            renderPath.shaderType = shaderMapEntry.ShaderType;
                        }

                        // fill in shader data
                        for (int i = 0; i < shaderMapEntry.SolutionIndices.Count; ++i)
                        {
                            int solutionIndex = (int)shaderMapEntry.SolutionIndices[i];
                            ShaderSolutionState state = path.SolutionStates[solutionIndex];
                            ShaderSolution solution = path.Solutions[solutionIndex];
                            PermutationPair pair = new PermutationPair();
                            pair.ps = new ShaderGraphPermutation();
                            pair.vs = new ShaderGraphPermutation();
                            pair.state = new SolutionState
                            {
                                SurfaceShaderNameHash = state.surfaceShaderNameHash,
                                VertexShaderFragmentNameHash = state.vertexShaderFragmentNameHash,
                                TessellationShaderFragmentNameHash = state.tessellationShaderFragmentNameHash,
                                GeometryDeclarationNameHash = state.geometryDeclarationHash,
                                TessellationEnable = state.tessellationEnable,
                                skinningMethodType = state.skinningMethod,
                                renderModeType = state.renderMode,
                                instancingType = state.instancingMethod
                            };

                            int lookupIndex = m_dbVersion > (int)ShaderDBVersion.BattlefieldV 
                                ? (int)solution.vertexPermutationIndex 
                                : solutionIndex;
                            uint geomDeclHash = path.GeomDeclLookupList[lookupIndex];
                            List<VertexElementBase> elems = geomDecls[geomDeclHash];

                            pair.GeometryDeclarationHash = geomDeclHash;
                            pair.DoubleSided = (solution.renderFlags & 0x01) != 0;
                            pair.blendModeType = solution.blendMode;
                            pair.PixelShader.VertexElements = elems;
                            int pixelPermutationIdx = (int)solution.pixelPermutationIndex;
                            if (pixelPermutationIdx > 0)
                            {
                                pair.ps.shaderDataLookup = path.PSPermutations[pixelPermutationIdx];
                                GetShaderPermutation(path.ShaderConstants[(int)solution.pixelConstantsIndex],
                                    path.ConstantFunctionBlocks.Count > 0 ? path.ConstantFunctionBlocks[(int)pair.ps.shaderDataLookup.ConstantFunctionBlocksIndex] : null,
                                    path.TextureFunctionBlocks.Count > 0 ? path.TextureFunctionBlocks[(int)pair.ps.shaderDataLookup.TextureFunctionBlocksIndex] : null,
                                    path.BufferFunctionBlocks.Count > 0 ? path.BufferFunctionBlocks[(int)pair.ps.shaderDataLookup.BufferFunctionBlocksIndex] : null,
                                    ref pair.ps);
                            }

                            pair.VertexShader.VertexElements = elems;

                            if (solution.vertexPermutationIndex != ulong.MaxValue)
                            {
                                pair.vs.shaderDataLookup = path.VSPermutations[(int)solution.vertexPermutationIndex];
                                GetShaderPermutation(path.ShaderConstants[(int)solution.vertexConstantsIndex],
                                    path.ConstantFunctionBlocks.Count > 0 ? path.ConstantFunctionBlocks[(int)pair.vs.shaderDataLookup.ConstantFunctionBlocksIndex] : null,
                                    path.TextureFunctionBlocks.Count > 0 ? path.TextureFunctionBlocks[(int)pair.vs.shaderDataLookup.TextureFunctionBlocksIndex] : null,
                                    path.BufferFunctionBlocks.Count > 0 ? path.BufferFunctionBlocks[(int)pair.vs.shaderDataLookup.BufferFunctionBlocksIndex] : null,
                                    ref pair.vs);
                            }

                            permutationPairs.Add(pair);
                        }
                    }
                }
                catch (Exception ex)
                {
                    failed = true;

                    App.Logger.LogError($"Encountered error building shader map in database: {entry.Name}" +
                        $"\nMessage ---\n{ex.Message}" +
                        $"\nStackTrace ---\n{ex.StackTrace}" +
                        $"\nTargetSite ---\n{ex.TargetSite}");
                }

                m_renderPaths.Add(path);
            }

            Loaded = !failed;
        }

        public override byte[] SaveBytes()
        {
            if (!Loaded)
            {
                return base.SaveBytes();
            }

            using (NativeWriter writer = new NativeWriter(new MemoryStream()))
            {
                if (m_dbVersion != (int)ShaderDBVersion.Anthem)
                {
                    writer.Write((uint)m_renderPaths.Count);
                }

                foreach (ShaderDbRenderPath path in m_renderPaths)
                {
                    path.Write(writer);
                }

                byte[] data = writer.ToByteArray();

                if (m_dbVersion == (int)ShaderDBVersion.Anthem)
                {
                    using (NativeWriter metaWriter = new NativeWriter(new MemoryStream()))
                    {
                        metaWriter.Write((uint)m_renderPaths.Count);
                        metaWriter.Write(m_anthemUnknown);
                        metaWriter.Write((uint)data.Length);
                        metaWriter.Write(m_dbVersion);
                        resMeta = metaWriter.ToByteArray();
                    }
                }

                return data;
            }
        }

        private void GetShaderPermutation(GenericShaderConstants constants,
            ConstantFunctionBlock constantFunctionBlock,
            TextureFunctionBlock textureFunctionBlock,
            BufferFunctionBlock bufferFunctionBlock,
            ref ShaderGraphPermutation permutation)
        {
            if (constantFunctionBlock != null)
            {
                foreach (ConstantFunctionBlock.Constant cfunc in constantFunctionBlock.Constants)
                {
                    permutation.ConstantFunctions.Add
                    (
                        new ConstantFunction
                        {
                            funcType = cfunc.constFunction,
                            CBufferIndex = cfunc.index,
                            ArraySize = cfunc.arraySize,
                            MatrixDims = cfunc.matrixDims
                        }
                    );
                }
            }

            if (textureFunctionBlock != null)
            {
                foreach (TextureFunctionBlock.Texture tfunc in textureFunctionBlock.Textures)
                {
                    permutation.TextureFunctions.Add
                    (
                        new TextureFunction
                        {
                            funcType = tfunc.constFunction,
                            texType = tfunc.valueType,
                            Index = tfunc.index
                        }
                    );
                }
            }

            if (bufferFunctionBlock != null)
            {
                foreach (BufferFunctionBlock.Buffer bfunc in bufferFunctionBlock.Buffers)
                {
                    permutation.BufferFunctions.Add
                    (
                        new BufferFunction
                        {
                            funcType = bfunc.constFunction,
                            bufType = bfunc.valueType,
                            Index = bfunc.index
                        }
                    );
                }
            }

            permutation.ValueConstants = constants.valueConstants;
            foreach (TextureConstant tex in constants.textureConstants)
            {
#if false
                if (!textureHashMap.ContainsKey(tex.nameHash))
                {
                    // I've only seen this happen with Unbound
                    // probably some debug texture that doesn't exist in retail builds
                    permutation.TextureConstants.Add($"Unknown texture: 0x{tex.nameHash:X8}");
                }
                else
                {
                    permutation.TextureConstants.Add(tex.name);
                }
#endif

                string name = tex.name ?? "";
                EbxAssetEntry entry = App.AssetManager.GetEbxEntry(name);
                while (entry == null && name.Length != 0)
                {
                    name = name.Remove(name.Length - 1, 1);
                    entry = App.AssetManager.GetEbxEntry(name);
                }

                permutation.TextureConstants.Add
                (
                    new ConstantTexture
                    {
                        Name = name,
                        Index = tex.index,
                        nameHash = tex.nameHash
                    }
                );
            }
            foreach (ExternalValueConstant val in constants.externalValueConstants)
            {
                Type extType = TypeLibrary.GetType("ExternalValueConstantType");
                permutation.ExternalValueConstants.Add
                (
                    new ExternalValue
                    {
                        Name = val.name,
                        Type = extType == null ? "ExternalValueConstantType_Vec" : extType.GetEnumName(val.type),
                        Required = Convert.ToBoolean(val.required),
                        DefaultValue = val.defaultValue
                    }
                );
            }
            foreach (ExternalTextureConstant tex in constants.externalTextureConstants)
            {
                permutation.ExternalTextureConstants.Add(tex.name);
            }
            foreach (ExternalBufferConstant buf in constants.externalBufferConstants)
            {
                Type extType = TypeLibrary.GetType("ShaderValueType");
                permutation.ExternalBufferConstants.Add
                (
                    new ExternalBuffer
                    {
                        Name = buf.name,
                        Required = Convert.ToBoolean(buf.required),
                        Type = extType.GetEnumName(buf.valueType)
                    }
                );
            }
            permutation.SamplerStates = constants.samplerStates;
        }
    }
}
