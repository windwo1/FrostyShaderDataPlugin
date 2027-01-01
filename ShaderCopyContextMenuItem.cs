using Frosty.Core;
using Frosty.Core.Windows;
using FrostySdk;
using FrostySdk.Managers;
using ShaderDataPlugin.Resources;
using ShaderDataPlugin.Windows;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShaderDataPlugin
{
    public class ShaderCopyContextMenuItem : DataExplorerContextMenuExtension
    {
        public override string ContextItemName => "Copy Shader";

        public override RelayCommand ContextItemClicked => new RelayCommand((o) =>
        {
            EbxAssetEntry entry = App.SelectedAsset;

            if (entry.Type != "ShaderGraph")
            {
                App.Logger.LogError("Selected asset must be a 'ShaderGraph'");
                return;
            }

            ShaderCopyWindow win = new ShaderCopyWindow(entry);
            if (win.ShowDialog() == false)
                return;

            FrostyTaskWindow.Show("Copying Shader", "", (task) =>
            {
                ShaderCopier.Copy(entry, win.SelectedSourceDb, win.SelectedTargetDb);
            });

            App.Logger.Log($"Copied '{entry.Filename}' to {win.SelectedTargetDb.Path}");
        });
    }

    public static class ShaderCopier
    {
        public static void Copy(EbxAssetEntry shader, ResAssetEntry sourceEntry, ResAssetEntry targetEntry)
        {
            uint shaderKey = (uint)Utils.HashString(shader.Name, true);

            IShaderDatabase source = App.AssetManager.GetResAs<IShaderDatabase>(sourceEntry);
            IShaderDatabase target = App.AssetManager.GetResAs<IShaderDatabase>(targetEntry);

            foreach (ShaderDbRenderPath sourcePath in source.RenderPaths)
            {
                List<ShaderDbShaderMapEntry> entries = sourcePath.ShaderMapEntries.Where(e => e.Key == shaderKey).ToList();
                if (entries.Count == 0)
                    continue;

                ShaderDbRenderPath targetPath = target.RenderPaths.Find(p => RenderPathSame(p, sourcePath));
                if (targetPath == null)
                {
                    App.Logger.LogError("No render path found");
                    continue;
                }
                else if (targetPath.ShaderMapEntries.Any(e => e.Key == shaderKey))
                {
                    App.Logger.LogError($"Shader '{shader.Filename}' already exists in the target db");
                    continue;
                }

                new PathCopier(sourcePath, targetPath).Copy(entries);
            }

            App.AssetManager.ModifyRes(targetEntry.Name, target);

            shader.AddToBundle(targetEntry.Bundles[0]);
        }

        private static bool RenderPathSame(ShaderDbRenderPath a, ShaderDbRenderPath b)
        {
            return a.RenderPath == b.RenderPath && a.QualityLevel == b.QualityLevel && a.Path == b.Path;
        }

        private class PathCopier
        {
            private ShaderDbRenderPath source;
            private ShaderDbRenderPath target;
            private uint version;

            private Dictionary<(object, ulong), ulong> moved = new Dictionary<(object, ulong), ulong>();

            public PathCopier(ShaderDbRenderPath sourcePath, ShaderDbRenderPath targetPath)
            {
                source = sourcePath;
                target = targetPath;
                version = sourcePath.DbVersion;
            }

            public void Copy(List<ShaderDbShaderMapEntry> entries)
            {
                foreach (ShaderDbShaderMapEntry entry in entries)
                {
                    for (int i = 0; i < entry.SolutionIndices.Count; i++)
                        entry.SolutionIndices[i] = CopySolution((int)entry.SolutionIndices[i]);

                    target.ShaderMapEntries.Add(entry);
                }
            }

            private uint CopySolution(int index)
            {
                ShaderSolution solution = source.Solutions[index];

                bool emptyPS = solution.pixelPermutationIndex == 0
                    && source.PSPermutations.Count > 0 && IsEmpty(source.PSPermutations[0])
                    && target.PSPermutations.Count > 0 && IsEmpty(target.PSPermutations[0]);

                ulong sourceVS = solution.vertexPermutationIndex;

                solution.vertexPermutationIndex = Move(source.VSPermutations, target.VSPermutations, sourceVS, p =>
                {
                    Remap(p);
                    if (version > (uint)ShaderDBVersion.BattlefieldV)
                        target.GeomDeclLookupList.Add(CopyGeometryDecl(source.GeomDeclLookupList[(int)sourceVS]));
                });
                if (!emptyPS)
                    solution.pixelPermutationIndex = Move(source.PSPermutations, target.PSPermutations, solution.pixelPermutationIndex, Remap);
                solution.geometryPermutationIndex = Move(source.GSPermutations, target.GSPermutations, solution.geometryPermutationIndex);
                solution.hullPermutationIndex = Move(source.HSPermutations, target.HSPermutations, solution.hullPermutationIndex, Remap);
                solution.domainPermutationIndex = Move(source.DSPermutations, target.DSPermutations, solution.domainPermutationIndex, Remap);

                solution.vertexConstantsIndex = MoveConstants(solution.vertexConstantsIndex);
                solution.pixelConstantsIndex = MoveConstants(solution.pixelConstantsIndex);
                if (version == (uint)ShaderDBVersion.DragonAgeInquisition)
                {
                    solution.daiUnk1 = MoveConstants(solution.daiUnk1);
                    solution.daiUnk2 = MoveConstants(solution.daiUnk2);
                }
                if (version > (uint)ShaderDBVersion.NFSRivals)
                {
                    solution.hullConstantsIndex = MoveConstants(solution.hullConstantsIndex);
                    solution.domainConstantsIndex = MoveConstants(solution.domainConstantsIndex);
                    solution.geometryConstantsIndex = MoveConstants(solution.geometryConstantsIndex);
                }

                ShaderSolutionState state = source.SolutionStates[index];
                uint newIndex = (uint)target.Solutions.Count;
                target.Solutions.Add(solution);
                target.SolutionStates.Add(state);

                if (version > (uint)ShaderDBVersion.BattlefieldV)
                    target.GeomDeclLookupList.Add(CopyGeometryDecl(state.geometryDeclarationHash));

                return newIndex;
            }

            private bool IsEmpty(ShaderPermutation permutation)
            {
                return permutation.ShaderSize == 0 && permutation.ShaderBytecodeGuid == Guid.Empty;
            }

            private ulong Move<T>(List<T> source, List<T> target, ulong index)
            {
                return Move(source, target, index, _ => { });
            }

            private ulong Move<T>(List<T> source, List<T> target, ulong index, Action<T> func)
            {
                if (index >= (ulong)source.Count)
                    return index;
                if (moved.TryGetValue((source, index), out ulong newIndex))
                    return newIndex;

                T item = source[(int)index];
                func(item);

                newIndex = (ulong)target.Count;
                target.Add(item);
                moved.Add((source, index), newIndex);
                return newIndex;
            }

            private ulong MoveConstants(ulong index)
            {
                return Move(source.ShaderConstants, target.ShaderConstants, index);
            }

            private void Remap(ShaderPermutation permutation)
            {
                permutation.ConstantsIndex = (uint)MoveConstants(permutation.ConstantsIndex);
                permutation.ConstantFunctionBlocksIndex = (uint)Move(source.ConstantFunctionBlocks, target.ConstantFunctionBlocks, permutation.ConstantFunctionBlocksIndex);
                permutation.TextureFunctionBlocksIndex = (uint)Move(source.TextureFunctionBlocks, target.TextureFunctionBlocks, permutation.TextureFunctionBlocksIndex);
                permutation.BufferFunctionBlocksIndex = (uint)Move(source.BufferFunctionBlocks, target.BufferFunctionBlocks, permutation.BufferFunctionBlocksIndex);
            }

            private uint CopyGeometryDecl(uint lookup)
            {
                if (version >= (uint)ShaderDBVersion.Anthem && version != (uint)ShaderDBVersion.StarWarsSquadrons)
                {
                    ShaderDbGeometryDeclaration decl = source.GeometryDeclarations[(int)lookup];
                    int i = target.GeometryDeclarations.FindIndex(d =>
                    {
                        return d.VertexElements
                            .Cast<VertexElement_New>()
                            .Select(e => (e.format, e.classification, e.offset, e.streamIndex))
                            .SequenceEqual(decl.VertexElements.Cast<VertexElement_New>()
                            .Select(e => (e.format, e.classification, e.offset, e.streamIndex)));
                    });
                    return (uint)i;
                }

                if (!target.GeometryDeclarations.Any(d => d.Hash == lookup))
                    target.GeometryDeclarations.Add(source.GeometryDeclarations.First(d => d.Hash == lookup));
                return lookup;
            }
        }
    }
}
