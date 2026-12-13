using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;

namespace PSW.Tests.EditMode
{
    public sealed class ProjectSetupTests
    {
        [TestCase("PSW.Domain", new string[] { })]
        [TestCase("PSW.Application", new[] { "PSW.Domain" })]
        [TestCase("PSW.AI", new[] { "PSW.Domain" })]
        [TestCase("PSW.Unity", new[] { "PSW.Domain", "PSW.Application", "PSW.AI" })]
        public void ProjectAssembly_WhenCompiled_ReferencesOnlyItsDependencies(string name, string[] expected)
        {
            Assembly assembly = CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Single(candidate => candidate.name == name);
            string[] dependencies = assembly.assemblyReferences
                .Select(reference => reference.name)
                .Where(reference => reference.StartsWith("PSW.", System.StringComparison.Ordinal))
                .ToArray();

            Assert.That(dependencies, Is.EquivalentTo(expected));
        }

        [Test]
        public void BuildSettings_WhenReadingEnabledScenes_StartWithMenuAndBattle()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .Take(2)
                .ToArray();

            Assert.That(scenes, Is.EqualTo(new[]
            {
                "Assets/PiratesShipWars/Scenes/MainMenu.unity",
                "Assets/PiratesShipWars/Scenes/Battle.unity"
            }));
        }
    }
}
