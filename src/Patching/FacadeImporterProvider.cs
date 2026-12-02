using Mono.Cecil;
using System.Collections.Generic;

namespace Oxide.Patcher.Patching
{
    /// <summary>
    /// Makes imported .NET types reference the facade assembly the module already uses instead of the private core library
    /// </summary>
    public class FacadeImporterProvider : IMetadataImporterProvider
    {
        public IMetadataImporter GetMetadataImporter(ModuleDefinition module) => new FacadeImporter(module);

        private sealed class FacadeImporter : DefaultMetadataImporter
        {
            private const string PrivateCoreLibrary = "System.Private.CoreLib";

            private Dictionary<string, AssemblyNameReference> _forwards;

            public FacadeImporter(ModuleDefinition module) : base(module)
            {
            }

            protected override IMetadataScope ImportScope(TypeReference type)
            {
                string source = type.Scope is ModuleDefinition definition ? definition.Assembly?.Name.Name : type.Scope.Name;
                if (source == PrivateCoreLibrary && GetForwards().TryGetValue(type.FullName, out AssemblyNameReference facade))
                {
                    return facade;
                }

                return base.ImportScope(type);
            }

            private Dictionary<string, AssemblyNameReference> GetForwards()
            {
                if (_forwards != null)
                {
                    return _forwards;
                }

                _forwards = new Dictionary<string, AssemblyNameReference>();
                foreach (AssemblyNameReference reference in module.AssemblyReferences)
                {
                    if (reference.Name == PrivateCoreLibrary)
                    {
                        continue;
                    }

                    AssemblyDefinition assembly;
                    try
                    {
                        assembly = module.AssemblyResolver.Resolve(reference);
                    }
                    catch (AssemblyResolutionException)
                    {
                        continue;
                    }

                    if (assembly == null || !assembly.MainModule.HasExportedTypes)
                    {
                        continue;
                    }

                    foreach (ExportedType exported in assembly.MainModule.ExportedTypes)
                    {
                        if (exported.Scope.Name == PrivateCoreLibrary && !_forwards.ContainsKey(exported.FullName))
                        {
                            _forwards[exported.FullName] = reference;
                        }
                    }
                }

                return _forwards;
            }
        }
    }
}
