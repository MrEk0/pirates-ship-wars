using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;

namespace PSW.Tests.EditMode
{
    public sealed class ProjectSetupTests
    {
        [TestCase("PSW.Unity", new string[] { })]
        [TestCase("PSW.Editor", new[] { "PSW.Unity" })]
        [TestCase("PSW.Tests.EditMode", new[] { "PSW.Unity" })]
        [TestCase("PSW.Tests.PlayMode", new[] { "PSW.Unity" })]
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
