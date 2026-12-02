using Mono.Cecil;
using System;
using System.Collections.Generic;
using System.IO;

namespace Oxide.Patcher.Patching
{
    /// <summary>
    /// Allows Mono.Cecil to locate assemblies when trying to build references
    /// </summary>
    public class PatcherAssemblyResolver : DefaultAssemblyResolver
    {
        private readonly Dictionary<string, AssemblyDefinition> _memoryCache = new Dictionary<string, AssemblyDefinition>();

        /// <summary>
        /// Initializes a new instance of the AssemblyResolver class
        /// </summary>
        public PatcherAssemblyResolver(string path)
        {
            if (path == null) throw new ArgumentNullException("path");
            if (!Directory.Exists(path)) throw new DirectoryNotFoundException("Directory not found: " + path);
            AddSearchDirectory(path);
            foreach (string directory in GetRuntimeDirectories(path))
            {
                AddSearchDirectory(directory);
            }
        }

        /// <summary>
        /// Gets the folders of a .NET runtime shipped inside the target directory
        /// </summary>
        public static IEnumerable<string> GetRuntimeDirectories(string path)
        {
            foreach (string platform in Directory.GetDirectories(path))
            {
                string shared = Path.Combine(platform, "shared", "Microsoft.NETCore.App");
                if (!Directory.Exists(shared))
                {
                    continue;
                }

                foreach (string version in Directory.GetDirectories(shared))
                {
                    yield return version;
                }
            }
        }

        /// <summary>
        /// Gets the path of an assembly in the target directory or in a .NET runtime shipped inside it
        /// </summary>
        public static string FindAssemblyFile(string path, string name)
        {
            string file = Path.Combine(path, name + ".dll");
            if (File.Exists(file))
            {
                return file;
            }

            foreach (string directory in GetRuntimeDirectories(path))
            {
                string candidate = Path.Combine(directory, name + ".dll");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return file;
        }

        /// <summary>
        /// Gets a type from a module, following the type forwards of a facade assembly
        /// </summary>
        public static TypeDefinition FindType(ModuleDefinition module, string fullName)
        {
            TypeDefinition type = module.GetType(fullName);
            if (type != null || !module.HasExportedTypes)
            {
                return type;
            }

            foreach (ExportedType exported in module.ExportedTypes)
            {
                if (exported.FullName != fullName)
                {
                    continue;
                }

                try
                {
                    return exported.Resolve();
                }
                catch (AssemblyResolutionException)
                {
                    return null;
                }
            }

            return null;
        }

        public override AssemblyDefinition Resolve(AssemblyNameReference name)
        {
            if (_memoryCache.TryGetValue(name.FullName, out AssemblyDefinition cached))
            {
                return cached;
            }

            foreach (string dir in GetSearchDirectories())
            {
                foreach (string ext in new[] { ".dll", ".exe" })
                {
                    string path = Path.Combine(dir, name.Name + ext);
                    if (!File.Exists(path)) continue;
                    try
                    {
                        AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(new MemoryStream(File.ReadAllBytes(path)), new ReaderParameters { AssemblyResolver = this });
                        _memoryCache[name.FullName] = assembly;
                        return assembly;
                    }
                    catch (BadImageFormatException) { }
                }
            }

            return base.Resolve(name);
        }
    }
}
