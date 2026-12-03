using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Oxide.Patcher
{
    internal static class Startup
    {
        [STAThread]
        private static void Main(string[] args)
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveEmbedded;
            Run(args);
        }

        // Kept out of Main so Program, which needs the embedded assemblies, loads after the resolver is registered
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Run(string[] args) => Program.Run(args);

        private static Assembly ResolveEmbedded(object sender, ResolveEventArgs args)
        {
            string resourceName = $"Oxide.Patcher.Dependencies.{new AssemblyName(args.Name).Name}.dll";
            if (resourceName.Contains("resources.dll"))
            {
                return null;
            }

            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    return null;
                }
                byte[] assemblyData = new byte[stream.Length];
                stream.Read(assemblyData, 0, assemblyData.Length);
                return Assembly.Load(assemblyData);
            }
        }
    }
}
