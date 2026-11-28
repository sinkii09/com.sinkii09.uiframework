using System;
using System.Collections.Generic;
using System.Reflection;

namespace Sinkii09.UIFramework.Testing
{
    /// <summary>
    /// Finds every <see cref="InvariantAttribute"/> in the loaded assemblies: ID → test methods ("Type.Method").
    /// In the Editor all test assemblies (EditMode and PlayMode) are loaded, so one EditMode test sees both.
    /// </summary>
    public static class InvariantIndex
    {
        public static IReadOnlyDictionary<string, List<string>> FindInLoadedAssemblies()
        {
            var index = new Dictionary<string, List<string>>();
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.IsDynamic) continue;
                foreach (var type in LoadableTypes(assembly))
                {
                    foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                                                           BindingFlags.Static | BindingFlags.DeclaredOnly))
                    {
                        foreach (var attribute in method.GetCustomAttributes<InvariantAttribute>(false))
                        {
                            if (!index.TryGetValue(attribute.Id, out var tests)) index[attribute.Id] = tests = new List<string>();
                            tests.Add($"{type.FullName}.{method.Name}");
                        }
                    }
                }
            }
            return index;
        }

        private static IEnumerable<Type> LoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException partial)
            {
                // Some editor assemblies reference optional packages; the types that did load still count.
                var loaded = new List<Type>();
                foreach (var type in partial.Types) if (type != null) loaded.Add(type);
                return loaded;
            }
        }
    }
}
