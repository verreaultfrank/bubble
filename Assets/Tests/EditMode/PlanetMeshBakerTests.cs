using System.IO;
using System.Text;
using Bubbling.Editor.Levels;
using Bubbling.Simulation.Levels;
using Bubbling.Simulation.Planets;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class PlanetMeshBakerTests
    {
        [Test]
        [Category("PrePush")]
        public void PlanetMesh_FollowsTheHeightFunction_InUnitDiameterSpace()
        {
            LevelDefinition definition = LevelFixtures.WithRelief(
                LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium),
                new ReliefFeature(ReliefShape.Hill, 30f, 0f, 0f, 0f, 6f, 2f, false),
                new ReliefFeature(ReliefShape.Crater, 120f, 90f, 0f, 0f, 5f, 1.5f, true));
            Relief relief = Relief.For(definition);
            float planetRadius = PlanetRadii.For(PlanetRadiusStep.Medium);

            Mesh mesh = PlanetMeshBaker.Build(definition, 16);

            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                // PlanetView scales the Planet by twice its radius.
                Vector3 world = vertices[i] * (planetRadius * 2f);
                Assert.That(world.magnitude, Is.EqualTo(planetRadius + relief.HeightAt(world)).Within(1e-3f), $"vertex {i}");
            }

            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void PlanetMesh_PutsBlockingRelief_InItsOwnMaterialSlot()
        {
            LevelDefinition definition = LevelFixtures.WithRelief(
                LevelFixtures.MakeDefinition(PlanetRadiusStep.Medium),
                new ReliefFeature(ReliefShape.Hill, 30f, 0f, 0f, 0f, 6f, 2f, false),
                new ReliefFeature(ReliefShape.Ridge, 90f, 180f, 90f, 20f, 3f, 4f, true));
            Relief relief = Relief.For(definition);

            Mesh mesh = PlanetMeshBaker.Build(definition, 32);

            Assert.That(mesh.subMeshCount, Is.EqualTo(2));
            int[] blocking = mesh.GetTriangles(PlanetMeshBaker.BlockingSubmesh);
            int[] ground = mesh.GetTriangles(PlanetMeshBaker.GroundSubmesh);
            Assert.That(blocking.Length, Is.GreaterThan(0));
            Assert.That(ground.Length, Is.GreaterThan(blocking.Length));
            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < blocking.Length; i += 3)
            {
                Assert.That(relief.IsBlockingAt(vertices[blocking[i]] + vertices[blocking[i + 1]] + vertices[blocking[i + 2]]), Is.True);
            }

            for (int i = 0; i < ground.Length; i += 3)
            {
                Vector3 a = vertices[ground[i]];
                Vector3 b = vertices[ground[i + 1]];
                Vector3 c = vertices[ground[i + 2]];
                Assert.That(relief.IsBlockingAt(a + b + c), Is.False);
                Assert.That(Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c), Is.GreaterThan(0f), "every triangle faces out");
            }

            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(definition);
        }

        [Test]
        [Category("PrePush")]
        public void PlanetMeshAsset_IsBinary_AndKeepsItsMeshIdOnRebake()
        {
            const string Folder = "Assets/PlanetMeshBakerTestTemp";
            AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.CreateFolder("Assets", "PlanetMeshBakerTestTemp");
            try
            {
                LevelDefinition definition = LevelFixtures.WithRelief(
                    LevelFixtures.MakeDefinition(PlanetRadiusStep.Small),
                    new ReliefFeature(ReliefShape.Hill, 30f, 0f, 0f, 0f, 6f, 2f, false));
                AssetDatabase.CreateAsset(definition, Folder + "/Baked.asset");

                Mesh first = PlanetMeshBaker.BakeAsset(definition);
                string path = PlanetMeshBaker.AssetPath(definition);
                Assert.That(path, Is.EqualTo(Folder + "/Baked_Planet.asset"));
                Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(first, out string guid, out long fileId), Is.True);
                Mesh second = PlanetMeshBaker.BakeAsset(definition);
                Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(second, out string guidAgain, out long fileIdAgain), Is.True);

                Assert.That(AssetDatabase.GetMainAssetTypeAtPath(path).Name, Is.EqualTo("BakedPlanetMesh"));
                Assert.That(AssetDatabase.LoadAssetAtPath<Mesh>(path), Is.SameAs(second));
                Assert.That((guidAgain, fileIdAgain), Is.EqualTo((guid, fileId)), "scenes keep their reference to the Mesh");
                byte[] head = new byte[5];
                using (FileStream file = File.OpenRead(path))
                {
                    file.Read(head, 0, head.Length);
                }

                Assert.That(Encoding.ASCII.GetString(head), Is.Not.EqualTo("%YAML"), "ADR 0009: the Planet mesh file is binary");
            }
            finally
            {
                AssetDatabase.DeleteAsset(Folder);
            }
        }

        [Test]
        [Category("PrePush")]
        public void PlanetMesh_WithoutRelief_HasNoBlockingTriangles()
        {
            LevelDefinition definition = LevelFixtures.MakeDefinition(PlanetRadiusStep.Small);

            Mesh mesh = PlanetMeshBaker.Build(definition, 8);

            Assert.That(mesh.GetTriangles(PlanetMeshBaker.BlockingSubmesh).Length, Is.EqualTo(0));
            Assert.That(mesh.bounds.extents.x, Is.EqualTo(0.5f).Within(1e-4f), "Unity's sphere size");
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(definition);
        }
    }
}
