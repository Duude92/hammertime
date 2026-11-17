using System;
using System.Collections.Generic;
using System.ComponentModel.Composition.Hosting;
using System.ComponentModel.Composition.Primitives;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Sledge.Common
{
    public class ValidAssembliesInDirectoryContainer : ComposablePartCatalog
    {
        private readonly string _directory;
        private readonly Lazy<AggregateCatalog> _innerCatalog;

        public ValidAssembliesInDirectoryContainer(string directory)
        {
            _directory = directory;
            _innerCatalog = new Lazy<AggregateCatalog>(CreateInnerCatalog);
        }

        private AggregateCatalog CreateInnerCatalog()
        {
            var parts = new List<ComposablePartCatalog>();

            var dir = _directory;
            foreach (var dll in Directory.GetFiles(dir, "*.dll").Union(Directory.GetFiles(dir, "*.exe")))
            {
                try
                {
                    // See if the assembly is managed
                    AssemblyName.GetAssemblyName(dll);
                    var asm = Assembly.LoadFrom(dll);
                    try
                    {
                        // Verify types can be enumerated
                        asm.GetTypes();
                        parts.Add(new AssemblyCatalog(asm));
                    }
                    catch (ReflectionTypeLoadException ex)
                    {
                        // If some types in the assembly reference missing dependencies,
                        // load the types that are valid instead of failing the entire catalog
                        var validTypes = ex.Types.Where(t => t != null).ToArray();
                        if (validTypes.Length > 0)
                        {
                            parts.Add(new TypeCatalog(validTypes));
                        }
                    }
                }
                catch
                {
                    // Invalid assembly; Skip
                    continue;
                }
            }

            return new AggregateCatalog(parts);
        }
        
        public override IEnumerator<ComposablePartDefinition> GetEnumerator()
        {
            return _innerCatalog.Value.GetEnumerator();
        }
    }
}