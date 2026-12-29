using Frosty.Controls;
using Frosty.Core;
using Frosty.Core.Controls;
using Frosty.Core.Windows;
using FrostySdk;
using FrostySdk.Attributes;
using FrostySdk.Ebx;
using FrostySdk.Interfaces;
using FrostySdk.IO;
using FrostySdk.Managers;
using ShaderDataPlugin.Resources;


#if FROSTY_107
using FrostySdk.Managers.Entries;
#endif
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;

namespace ShaderDataPlugin
{

    public enum ShaderType
    {
        PixelShader,
        VertexShader
    }

    public class ShaderDb
    {
        public bool Loaded { get; private set; }

        #region Fields
        private AssetEntry assetEntry;
        private ILogger logger;

        private static Dictionary<uint, List<RenderPath>> shaderMap = new Dictionary<uint, List<RenderPath>>();
        private static Dictionary<uint, long> shaderMapOffsets = new Dictionary<uint, long>();

        private string mapCachePath;
        private const uint cacheVersion = 6;

        private uint dbSize = 0;
        static bool firstTimeLoad = true;
        #endregion

        public ShaderDb(ILogger inLogger)
        {
            logger = inLogger;
        }

        public ShaderDb(AssetEntry asset, ILogger inLogger)
        {
            assetEntry = asset;
            logger = inLogger;
        }

        /// <summary>
        /// Loads ShaderDb data into memory on the initial load. Subsequent loads pull from the built cache
        /// </summary>
        /// <param name="targetData">The data to be displayed in the property grid</param>
        /// <param name="task"></param>
        public void Load(ShaderGraphData targetData = null)
        {
            string baseCachePath = Path.Combine(Environment.CurrentDirectory, "Caches", "ShaderData");
            Directory.CreateDirectory(baseCachePath);

            mapCachePath = Path.Combine(baseCachePath, ProfilesLibrary.CacheName + "_shaders.cache");

            if (!firstTimeLoad)
            {
                targetData.Guid = ((EbxAssetEntry)assetEntry).Guid;
                targetData.Name = assetEntry.Name;
            }

            if (firstTimeLoad)
            {
                bool needsRewrite = true;
                if (File.Exists(mapCachePath))
                {
                    using (var reader = new NativeReader(new FileStream(mapCachePath, FileMode.Open)))
                    {
                        if (reader.ReadUInt() == cacheVersion)
                        {
                            needsRewrite = false;
                        }
                    }
                }

                if (needsRewrite)
                {
                    IEnumerable<ResAssetEntry> shaderDbs = App.AssetManager.EnumerateRes((uint)Utils.HashString("IShaderDatabase", true));
                    int dbCount = shaderDbs.Count();
                    int progress = 0;
                    bool failed = false;
                    foreach (ResAssetEntry resEntry in shaderDbs)
                    {
                        logger?.Log($"Loading database: {resEntry.Name}", (progress++ / (double)dbCount) * 100.0);
                        IShaderDatabase db = App.AssetManager.GetResAs<IShaderDatabase>(resEntry);
                        if (!db.Loaded)
                        {
                            logger?.Log($"A shader database has failed to load");
                            failed = true;
                            break;
                        }

                        foreach (var kvp in db.ShaderMap)
                        {
                            if (!shaderMap.TryGetValue(kvp.Key, out List<RenderPath> paths))
                            {
                                paths = new List<RenderPath>();
                                shaderMap[kvp.Key] = paths;
                            }

                            foreach (RenderPath source in kvp.Value)
                            {
                                RenderPath target = paths.Find(x => x.RenderPathName == source.RenderPathName);
                                if (target == null)
                                {
                                    target = new RenderPath { RenderPathName = source.RenderPathName };
                                    paths.Add(target);
                                }

                                target.shaderType = source.shaderType;
                                target.PermutationPairs.AddRange(source.PermutationPairs);
                            }
                        }
                    }
                    firstTimeLoad = failed;

                    logger?.Log("Writing Shader Cache");
                    WriteShaderMapCache();
                }
                else
                {
                    firstTimeLoad = false;
                }

                logger?.Log("Loading Shader Database");
                ReadShaderMapCache();
            }
            else
            {
                uint shaderHash = (uint)Utils.HashString(assetEntry.Name, true);
                if (shaderMapOffsets.ContainsKey(shaderHash) && !firstTimeLoad)
                {
                    Loaded = true;
                    targetData.RenderPaths = GetShaderMapEntry(shaderHash);
                }
                else
                {
                    Loaded = false;
                    logger?.Log($"Shader {assetEntry.Filename} not found in any database");
                }
            }
        }

        private List<RenderPath> GetShaderMapEntry(uint key)
        {
            long offset = shaderMapOffsets[key];
            List<RenderPath> renderPaths = new List<RenderPath>();
            using (var reader = new NativeReader(new FileStream(mapCachePath, FileMode.Open)))
            {
                reader.BaseStream.Seek(offset, SeekOrigin.Begin);
                int renderPathCount = reader.ReadInt();
                
                for (int i = 0; i < renderPathCount; i++)
                {
                    string renderPathName = reader.ReadNullTerminatedString();
                    uint shaderType = reader.ReadUInt();

                    List<PermutationPair> pairs = new List<PermutationPair>();
                    int pairCount = reader.ReadInt();
                    for (int j = 0; j < pairCount; j++)
                    {
                        var pair = new PermutationPair
                        {
                            DoubleSided = reader.ReadBoolean(),
                            GeometryDeclarationHash = reader.ReadUInt(),
                            blendModeType = reader.ReadUInt(),
                            state = new SolutionState
                            {
                                SurfaceShaderNameHash = reader.ReadUInt(),
                                VertexShaderFragmentNameHash = reader.ReadUInt(),
                                TessellationShaderFragmentNameHash = reader.ReadUInt(),
                                GeometryDeclarationNameHash = reader.ReadUInt(),
                                TessellationEnable = reader.ReadBoolean(),
                                skinningMethodType = reader.ReadUInt(),
                                renderModeType = reader.ReadUInt(),
                                instancingType = reader.ReadUInt(),
                            },
                            ps = ReadPermutation(reader),
                            vs = ReadPermutation(reader),
                        };

                        pairs.Add(pair);
                    }

                    var path = new RenderPath
                    {
                        RenderPathName = renderPathName,
                        shaderType = shaderType,
                        PermutationPairs = pairs
                    };
                    renderPaths.Add(path);
                }
            }

            return renderPaths;
        }

        #region Read Cache
        private void ReadShaderMapCache()
        {
            using (var reader = new NativeReader(new FileStream(mapCachePath, FileMode.Open)))
            {
                // cacheVersion
                reader.ReadInt();

                int count = reader.ReadInt();
                for (int i = 0; i < count; i++)
                {
                    uint key = reader.ReadUInt();
                    long offset = reader.ReadLong();
                    long position = reader.BaseStream.Position;

                    shaderMapOffsets.Add(key, position);
                    reader.BaseStream.Seek(offset, SeekOrigin.Current);
                }
            }
        }

        private ShaderGraphPermutation ReadPermutation(NativeReader reader)
        {
            var constFuncs = new List<ConstantFunction>();
            int constFuncsCount = reader.ReadInt();
            for (int i = 0; i < constFuncsCount; i++)
            {
                constFuncs.Add(new ConstantFunction
                {
                    CBufferIndex = reader.ReadUInt(),
                    ArraySize = reader.ReadUInt(),
                    MatrixDims = reader.ReadUInt(),
                    funcType = reader.ReadUInt()
                });
            }

            var texFuncs = new List<TextureFunction>();
            int texFuncsCount = reader.ReadInt();
            for (int i = 0; i < texFuncsCount; i++)
            {
                texFuncs.Add(new TextureFunction
                {
                    Index = reader.ReadUInt(),
                    funcType = reader.ReadUInt(),
                    texType = reader.ReadUInt()
                });
            }

            var bufferFuncs = new List<BufferFunction>();
            int bufferFuncsCount = reader.ReadInt();
            for (int i = 0; i < bufferFuncsCount; i++)
            {
                bufferFuncs.Add(new BufferFunction
                {
                    Index = reader.ReadUInt(),
                    funcType = reader.ReadUInt(),
                    bufType = reader.ReadUInt()
                });
            }

            var valueConsts = new List<dynamic>();
            int valueConstsCount = reader.ReadInt();
            for (int i = 0; i < valueConstsCount; i++)
            {
                dynamic val = TypeLibrary.CreateObject("Vec4");
                val.x = reader.ReadFloat();
                val.y = reader.ReadFloat();
                val.z = reader.ReadFloat();
                val.w = reader.ReadFloat();

                valueConsts.Add(val);
            }

            var texConsts = new List<ConstantTexture>();
            int texConstsCount = reader.ReadInt();
            for (int i = 0; i < texConstsCount; i++)
            {
                texConsts.Add(new ConstantTexture
                {
                    Name = reader.ReadNullTerminatedString(),
                    Index = reader.ReadByte(),
                    textureType = reader.ReadByte(),
                    nameHash = reader.ReadUInt()
                });
            }

            var externalValueConsts = new List<ExternalValue>();
            int externalValueConstsCount = reader.ReadInt();
            for (int i = 0; i < externalValueConstsCount; i++)
            {
                string name = reader.ReadNullTerminatedString();

                dynamic val = TypeLibrary.CreateObject("Vec4");
                val.x = reader.ReadFloat();
                val.y = reader.ReadFloat();
                val.z = reader.ReadFloat();
                val.w = reader.ReadFloat();

                string type = reader.ReadNullTerminatedString();
                bool required = reader.ReadBoolean();

                externalValueConsts.Add(new ExternalValue
                {
                    Name = name,
                    DefaultValue = val,
                    Type = type,
                    Required = required
                });
            }

            var externalTexConsts = new List<CString>();
            int externalTexConstsCount = reader.ReadInt();
            for (int i = 0; i < externalTexConstsCount; i++)
            {
                externalTexConsts.Add(reader.ReadNullTerminatedString());
            }

            var externalBufferConsts = new List<ExternalBuffer>();
            int externalBufferConstsCount = reader.ReadInt();
            for (int i = 0; i < externalBufferConstsCount; i++)
            {
                externalBufferConsts.Add(new ExternalBuffer
                {
                    Name = reader.ReadNullTerminatedString(),
                    Type = reader.ReadNullTerminatedString(),
                    Required = reader.ReadBoolean()
                });
            }

            var samplerStates = new List<SamplerState>();
            int samplerStatesCount = reader.ReadInt();
            for (int i = 0; i < samplerStatesCount; i++)
            {
                uint index = reader.ReadUInt();
                var filter = (D3D11_FILTER)reader.ReadInt();
                var addressU = (D3D11_TEXTURE_ADDRESS_MODE)reader.ReadInt();
                var addressV = (D3D11_TEXTURE_ADDRESS_MODE)reader.ReadInt();
                var addressW = (D3D11_TEXTURE_ADDRESS_MODE)reader.ReadInt();
                float mipLODBias = reader.ReadFloat();
                uint maxAnisotropy = reader.ReadUInt();
                var comparisonFunc = (D3D11_COMPARISON_FUNC)reader.ReadInt();

                var borderColor = new List<float>();
                int borderColorCount = reader.ReadInt();
                for (int j = 0; j < borderColorCount; j++)
                {
                    borderColor.Add(reader.ReadFloat());
                }

                float minLOD = reader.ReadFloat();
                float maxLOD = reader.ReadFloat();
                ulong state = reader.ReadULong();

                samplerStates.Add(new SamplerState
                {
                    index = index,
                    desc = new D3D11_SAMPLER_DESC
                    {
                        Filter = filter,
                        AddressU = addressU,
                        AddressV = addressV,
                        AddressW = addressW,
                        MipLODBias = mipLODBias,
                        MaxAnisotropy = maxAnisotropy,
                        ComparisonFunc = comparisonFunc,
                        BorderColor = borderColor,
                        MinLOD = minLOD,
                        MaxLOD = maxLOD
                    },
                    state = state
                });
            }

            var vertexElements = new List<VertexElementBase>();
            int vertexElementsCount = reader.ReadInt();
            for (int i = 0; i < vertexElementsCount; i++)
            {
                string type = reader.ReadNullTerminatedString();
                if (type == "VertexElement_Old")
                {
                    vertexElements.Add(new VertexElement_Old
                    {
                        usage = reader.ReadByte(),
                        format = reader.ReadByte(),
                        offset = reader.ReadByte(),
                        streamIndex = reader.ReadByte(),
                        Stream = new VertexElement_Old.VertexStream
                        {
                            stride = reader.ReadByte(),
                            classification = reader.ReadByte()
                        }
                    });
                }
                else if (type == "VertexElement_New")
                {
                    vertexElements.Add(new VertexElement_New
                    {
                        format = reader.ReadByte(),
                        classification = reader.ReadByte(),
                        offset = reader.ReadByte(),
                        streamIndex = reader.ReadByte()
                    });
                }
            }

            var lookup = new ShaderPermutation
            {
                ShaderBytecodeGuid = reader.ReadGuid(),
                ShaderSize = reader.ReadUInt(),
                ConstantFunctionBlocksIndex = reader.ReadUInt(),
                TextureFunctionBlocksIndex = reader.ReadUInt(),
                BufferFunctionBlocksIndex = reader.ReadUInt(),
                DbOffset = reader.ReadLong(),
                DbPath = reader.ReadNullTerminatedString()
            };

            var permutation = new ShaderGraphPermutation
            {
                ConstantFunctions = constFuncs,
                TextureFunctions = texFuncs,
                BufferFunctions = bufferFuncs,
                ValueConstants = valueConsts,
                TextureConstants = texConsts,
                ExternalValueConstants = externalValueConsts,
                ExternalTextureConstants = externalTexConsts,
                ExternalBufferConstants = externalBufferConsts,
                SamplerStates = samplerStates,
                VertexElements = vertexElements,
                shaderDataLookup = lookup
            };

            return permutation;
        }
        #endregion

        #region Write Cache
        private void WriteShaderMapCache()
        {
            using (var writer = new NativeWriter(File.Open(mapCachePath, FileMode.Create)))
            {
                writer.Write(cacheVersion);

                writer.Write(shaderMap.Count);
                foreach (var kvp in shaderMap)
                {
                    writer.Write(kvp.Key);

                    long sizePos = writer.BaseStream.Position;
                    writer.Write(0L);
                    long dataStart = writer.BaseStream.Position;

                    writer.Write(kvp.Value.Count);
                    foreach (var renderPath in kvp.Value)
                    {
                        writer.WriteNullTerminatedString(renderPath.RenderPathName);
                        writer.Write(renderPath.shaderType);
                        writer.Write(renderPath.PermutationPairs.Count);
                        foreach (var pair in renderPath.PermutationPairs)
                        {
                            writer.Write(pair.DoubleSided);
                            writer.Write(pair.GeometryDeclarationHash);
                            writer.Write(pair.blendModeType);

                            var state = pair.SolutionState;
                            writer.Write(state.SurfaceShaderNameHash);
                            writer.Write(state.VertexShaderFragmentNameHash);
                            writer.Write(state.TessellationShaderFragmentNameHash);
                            writer.Write(state.GeometryDeclarationNameHash);
                            writer.Write(state.TessellationEnable);
                            writer.Write(state.skinningMethodType);
                            writer.Write(state.renderModeType);
                            writer.Write(state.instancingType);

                            WritePermutation(writer, pair.PixelShader);
                            WritePermutation(writer, pair.VertexShader);
                        }
                    }

                    long dataEnd = writer.BaseStream.Position;
                    writer.BaseStream.Position = sizePos;
                    writer.Write(dataEnd - dataStart);
                    writer.BaseStream.Position = dataEnd;
                }
            }
        }

        private void WritePermutation(NativeWriter writer, ShaderGraphPermutation permutation)
        {
            // ConstantFunctions (List<ConstantFunction>)
            writer.Write(permutation.ConstantFunctions.Count);
            foreach (var constFunc in permutation.ConstantFunctions)
            {
                writer.Write(constFunc.CBufferIndex);
                writer.Write(constFunc.ArraySize);
                writer.Write(constFunc.MatrixDims);
                writer.Write(constFunc.funcType);
            }

            // TextureFunctions (List<TextureFunction>)
            writer.Write(permutation.TextureFunctions.Count);
            foreach (var texFunc in permutation.TextureFunctions)
            {
                writer.Write(texFunc.Index);
                writer.Write(texFunc.funcType);
                writer.Write(texFunc.texType);
            }

            // BufferFunctions (List<BufferFunction>)
            writer.Write(permutation.BufferFunctions.Count);
            foreach (var bufferFunc in permutation.BufferFunctions)
            {
                writer.Write(bufferFunc.Index);
                writer.Write(bufferFunc.funcType);
                writer.Write(bufferFunc.bufType);
            }

            // ValueConstants (List<dynamic>)
            writer.Write(permutation.ValueConstants.Count);
            foreach (var valueConst in permutation.ValueConstants)
            {
                // always a FrostySdk.Ebx.Vec4
                writer.Write(valueConst.x);
                writer.Write(valueConst.y);
                writer.Write(valueConst.z);
                writer.Write(valueConst.w);
            }

            // TextureConstants (List<ConstantTexture>)
            writer.Write(permutation.TextureConstants.Count);
            foreach (var texConst in permutation.TextureConstants)
            {
                writer.WriteNullTerminatedString(texConst.Name);
                writer.Write(texConst.Index);
                writer.Write(texConst.textureType);
                writer.Write(texConst.nameHash);
            }

            // ExternalValueConstants (List<ExternalValue>)
            writer.Write(permutation.ExternalValueConstants.Count);
            foreach (var externalValueConst in permutation.ExternalValueConstants)
            {
                writer.WriteNullTerminatedString(externalValueConst.Name);

                // always a FrostySdk.Ebx.Vec4
                writer.Write(externalValueConst.DefaultValue.x);
                writer.Write(externalValueConst.DefaultValue.y);
                writer.Write(externalValueConst.DefaultValue.z);
                writer.Write(externalValueConst.DefaultValue.w);

                writer.WriteNullTerminatedString(externalValueConst.Type);
                writer.Write(externalValueConst.Required);
            }

            // ExternalTextureConstants (List<CString>)
            writer.Write(permutation.ExternalTextureConstants.Count);
            foreach (var externalTexConst in permutation.ExternalTextureConstants)
            {
                writer.WriteNullTerminatedString(externalTexConst);
            }

            // ExternalBufferConstants (List<ExternalBuffer>)
            writer.Write(permutation.ExternalBufferConstants.Count);
            foreach (var externalBufferConst in permutation.ExternalBufferConstants)
            {
                writer.WriteNullTerminatedString(externalBufferConst.Name);
                writer.WriteNullTerminatedString(externalBufferConst.Type);
                writer.Write(externalBufferConst.Required);
            }

            // SamplerStates (List<SamplerState>)
            writer.Write(permutation.SamplerStates.Count);
            foreach (var samplerState in permutation.SamplerStates)
            {
                writer.Write(samplerState.index);

                var desc = samplerState.desc;
                writer.Write((int)desc.Filter);
                writer.Write((int)desc.AddressU);
                writer.Write((int)desc.AddressV);
                writer.Write((int)desc.AddressW);
                writer.Write(desc.MipLODBias);
                writer.Write(desc.MaxAnisotropy);
                writer.Write((int)desc.ComparisonFunc);
                writer.Write(desc.BorderColor.Count);
                foreach (float value3 in desc.BorderColor)
                {
                    writer.Write(value3);
                }
                writer.Write(desc.MinLOD);
                writer.Write(desc.MaxLOD);

                writer.Write(samplerState.state);
            }

            // VertexElements (List<VertexElementBase>)
            writer.Write(permutation.VertexElements.Count);
            foreach (var vertexElement in permutation.VertexElements)
            {
                writer.WriteNullTerminatedString(vertexElement.GetType().Name);

                if (vertexElement is VertexElement_Old oldElement)
                {
                    writer.Write(oldElement.usage);
                    writer.Write(oldElement.format);
                    writer.Write(oldElement.offset);
                    writer.Write(oldElement.streamIndex);
                    writer.Write(oldElement.Stream.stride);
                    writer.Write(oldElement.Stream.classification);
                }
                else if (vertexElement is VertexElement_New newElement)
                {
                    writer.Write(newElement.format);
                    writer.Write(newElement.classification);
                    writer.Write(newElement.offset);
                    writer.Write(newElement.streamIndex);
                }
            }

            // shaderDataLookup (ShaderDataPermutation)
            var lookup = permutation.shaderDataLookup;
            writer.Write(lookup.ShaderBytecodeGuid.ToByteArray());
            writer.Write(lookup.ShaderSize);
            writer.Write(lookup.ConstantFunctionBlocksIndex);
            writer.Write(lookup.TextureFunctionBlocksIndex);
            writer.Write(lookup.BufferFunctionBlocksIndex);
            writer.Write(lookup.DbOffset);
            writer.WriteNullTerminatedString(lookup.DbPath);
        }
        #endregion
    }
}
