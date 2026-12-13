using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace PSW.Tests.EditMode
{
    public sealed class AssemblyBoundaryTests
    {
        [TestCase("PSW.Domain")]
        [TestCase("PSW.Application")]
        [TestCase("PSW.AI")]
        public void ManagedAssembly_WhenLoaded_HasNoEngineReferences(string assemblyName)
        {
            Assembly assembly = Assembly.Load(assemblyName);
            string[] engineReferences = assembly.GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .Where(name => name.StartsWith("UnityEngine", StringComparison.Ordinal)
                    || name.StartsWith("UnityEditor", StringComparison.Ordinal))
                .ToArray();

            Assert.That(engineReferences, Is.Empty);
        }
    }
}
