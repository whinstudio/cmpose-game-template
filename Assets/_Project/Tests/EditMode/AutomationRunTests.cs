using System;
using System.IO;
using Kturker.UnityBase.Core.Domain;
using NUnit.Framework;

namespace Kturker.UnityBase.Tests.EditMode
{
    public sealed class AutomationRunTests
    {
        private string directory;
        private bool activeBefore;

        [SetUp]
        public void CreateDirectory()
        {
            activeBefore = AutomationRun.Active;
            directory = Path.Combine(Path.GetTempPath(), "cmpose-automation-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void DeleteDirectory()
        {
            // Detect sets a static flag other tests read: put back what was there before
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
            Directory.CreateDirectory(directory);
            if (activeBefore) File.WriteAllText(Path.Combine(directory, AutomationRun.FlagFile), "");
            AutomationRun.Detect(directory, activeBefore);
            Directory.Delete(directory, true);
        }

        [Test]
        public void Is_not_active_without_a_flag_file()
        {
            Assert.That(AutomationRun.IsActiveIn(directory), Is.False);
        }

        [Test]
        public void Is_active_with_the_autoplay_flag_file()
        {
            File.WriteAllText(Path.Combine(directory, "compass-autoplay"), "");

            Assert.That(AutomationRun.IsActiveIn(directory), Is.True);
        }

        [Test]
        public void Is_active_with_the_capture_flag_file()
        {
            File.WriteAllText(Path.Combine(directory, "compass-capture"), "");

            Assert.That(AutomationRun.IsActiveIn(directory), Is.True);
        }

        [TestCase("compass-autoplay")]
        [TestCase("compass-capture")]
        public void Detect_ignores_a_flag_file_outside_a_development_build(string flagFile)
        {
            File.WriteAllText(Path.Combine(directory, flagFile), "");

            AutomationRun.Detect(directory, developmentBuild: false);

            Assert.That(AutomationRun.Active, Is.False);
        }

        [TestCase("compass-autoplay")]
        [TestCase("compass-capture")]
        public void Detect_reads_a_flag_file_in_a_development_build(string flagFile)
        {
            File.WriteAllText(Path.Combine(directory, flagFile), "");

            AutomationRun.Detect(directory, developmentBuild: true);

            Assert.That(AutomationRun.Active, Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Detect_is_not_active_without_a_flag_file(bool developmentBuild)
        {
            AutomationRun.Detect(directory, developmentBuild);

            Assert.That(AutomationRun.Active, Is.False);
        }

        [Test]
        public void Names_the_flag_files_compass_writes()
        {
            Assert.That(AutomationRun.FlagFile, Is.EqualTo("compass-autoplay"));
            Assert.That(AutomationRun.CaptureFlagFile, Is.EqualTo("compass-capture"));
        }
    }
}
