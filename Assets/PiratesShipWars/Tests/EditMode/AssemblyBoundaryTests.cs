using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Compilation;

namespace PSW.Tests.EditMode
{
    public sealed class AssemblyBoundaryTests
    {
        [TestCase("Domain")]
        [TestCase("Application")]
        [TestCase("AI")]
        public void GameLogic_SharesRuntimeAssemblyWithoutUnityImports(string folder)
        {
            string[] files = Directory.GetFiles($"Assets/PiratesShipWars/Scripts/{folder}", "*.cs",
                SearchOption.AllDirectories);
            Assert.That(files, Is.Not.Empty);
            var runtime = CompilationPipeline.GetAssemblies(AssembliesType.Player)
                .Single(assembly => assembly.name == "PSW.Unity");
            foreach (string file in files)
            {
                Assert.That(runtime.sourceFiles.Select(Path.GetFullPath), Does.Contain(Path.GetFullPath(file)));
                Assert.That(File.ReadAllText(file), Does.Not.Match(@"\b(UnityEngine|UnityEditor|PSW\.Unity)\b"), file);
            }
        }
    }
}
