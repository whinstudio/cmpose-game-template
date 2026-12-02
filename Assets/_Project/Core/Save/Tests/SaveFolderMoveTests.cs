using System;
using System.IO;
using NUnit.Framework;

namespace Kturker.UnityBase.Core.Save.Tests
{
    // On temporary folders of their own: never the real save folder
    public sealed class SaveFolderMoveTests
    {
        private string temp;
        private string external;
        private string internalRoot;

        private string ExternalSave => Path.Combine(external, "save");
        private string InternalSave => Path.Combine(internalRoot, "save");

        [SetUp]
        public void CreateFolders()
        {
            temp = Path.Combine(Path.GetTempPath(), "cmpose-save-move-" + Guid.NewGuid().ToString("N"));
            external = Path.Combine(temp, "external");
            internalRoot = Path.Combine(temp, "internal");
            Directory.CreateDirectory(external);
            Directory.CreateDirectory(internalRoot);
        }

        [TearDown]
        public void DropFolders()
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
        }

        private static void Write(string folder, string name, string text)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, name), text);
        }

        private static string Read(string folder, string name) => File.ReadAllText(Path.Combine(folder, name));

        [Test]
        public void Moves_every_save_file_into_a_missing_internal_folder_and_removes_the_external_one()
        {
            Write(ExternalSave, "progress.json", "{\"version\":1,\"data\":{\"level\":4}}");
            Write(ExternalSave, "progress.json.bak", "{\"version\":1,\"data\":{\"level\":3}}");
            Write(ExternalSave, "wallet.json", "{\"version\":2,\"data\":{\"coins\":50}}");

            var result = SaveFolderMove.Run(external, internalRoot);

            Assert.That(result.Moved, Is.EqualTo(3));
            Assert.That(result.KeptExternal, Is.Empty);
            Assert.That(result.ExternalFolderRemoved, Is.True);
            Assert.That(Read(InternalSave, "progress.json"), Is.EqualTo("{\"version\":1,\"data\":{\"level\":4}}"));
            Assert.That(Read(InternalSave, "progress.json.bak"), Is.EqualTo("{\"version\":1,\"data\":{\"level\":3}}"));
            Assert.That(Read(InternalSave, "wallet.json"), Is.EqualTo("{\"version\":2,\"data\":{\"coins\":50}}"));
            Assert.That(Directory.Exists(ExternalSave), Is.False);
        }

        [Test]
        public void Moves_into_an_empty_internal_folder()
        {
            Directory.CreateDirectory(InternalSave);
            Write(ExternalSave, "progress.json", "external");

            var result = SaveFolderMove.Run(external, internalRoot);

            Assert.That(result.Moved, Is.EqualTo(1));
            Assert.That(Read(InternalSave, "progress.json"), Is.EqualTo("external"));
            Assert.That(Directory.Exists(ExternalSave), Is.False);
        }

        [Test]
        public void Never_overwrites_an_internal_file_and_keeps_that_external_copy()
        {
            Write(InternalSave, "progress.json", "internal");
            Write(ExternalSave, "progress.json", "external, other");
            Write(ExternalSave, "wallet.json", "coins");

            var result = SaveFolderMove.Run(external, internalRoot);

            Assert.That(Read(InternalSave, "progress.json"), Is.EqualTo("internal"));
            Assert.That(Read(InternalSave, "wallet.json"), Is.EqualTo("coins"));
            Assert.That(result.Moved, Is.EqualTo(1));
            Assert.That(result.KeptExternal, Is.EqualTo(new[] { "progress.json" }));
            Assert.That(result.ExternalFolderRemoved, Is.False);
            Assert.That(Read(ExternalSave, "progress.json"), Is.EqualTo("external, other"));
            Assert.That(File.Exists(Path.Combine(ExternalSave, "wallet.json")), Is.False);
        }

        [Test]
        public void An_internal_file_equal_to_the_external_one_counts_as_moved()
        {
            Write(InternalSave, "progress.json", "same");
            Write(ExternalSave, "progress.json", "same");

            var result = SaveFolderMove.Run(external, internalRoot);

            Assert.That(result.Moved, Is.EqualTo(1));
            Assert.That(result.KeptExternal, Is.Empty);
            Assert.That(Directory.Exists(ExternalSave), Is.False);
        }

        [Test]
        public void Does_nothing_without_an_external_folder()
        {
            Write(InternalSave, "progress.json", "internal");

            foreach (var from in new[] { null, "", Path.Combine(temp, "unmounted") })
            {
                var result = SaveFolderMove.Run(from, internalRoot);

                Assert.That(result.Moved, Is.EqualTo(0), from ?? "null");
                Assert.That(result.KeptExternal, Is.Empty);
                Assert.That(result.ExternalFolderRemoved, Is.False);
            }
            Assert.That(Read(InternalSave, "progress.json"), Is.EqualTo("internal"));
        }

        [Test]
        public void Does_nothing_without_an_external_save_folder()
        {
            Write(external, "notes.txt", "other");

            var result = SaveFolderMove.Run(external, internalRoot);

            Assert.That(result.Moved, Is.EqualTo(0));
            Assert.That(Directory.Exists(InternalSave), Is.False);
            Assert.That(Read(external, "notes.txt"), Is.EqualTo("other"));
        }

        [Test]
        public void Does_nothing_when_both_folders_are_the_same()
        {
            Write(ExternalSave, "progress.json", "one");

            var result = SaveFolderMove.Run(external, external + Path.DirectorySeparatorChar);

            Assert.That(result.Moved, Is.EqualTo(0));
            Assert.That(Read(ExternalSave, "progress.json"), Is.EqualTo("one"));
        }

        [Test]
        public void A_second_run_changes_nothing()
        {
            Write(ExternalSave, "progress.json", "external");
            SaveFolderMove.Run(external, internalRoot);
            Write(InternalSave, "progress.json.tmp", "written after the move");

            var again = SaveFolderMove.Run(external, internalRoot);

            Assert.That(again.Moved, Is.EqualTo(0));
            Assert.That(again.KeptExternal, Is.Empty);
            Assert.That(Read(InternalSave, "progress.json"), Is.EqualTo("external"));
            Assert.That(Read(InternalSave, "progress.json.tmp"), Is.EqualTo("written after the move"));
        }

        [Test]
        public void Leaves_every_other_file_of_the_external_folder_including_the_flag_files()
        {
            Write(external, "compass-capture", "");
            Write(external, "compass-autoplay", "");
            Write(Path.Combine(external, "Unity"), "cache.bin", "cache");
            Write(ExternalSave, "progress.json", "external");

            SaveFolderMove.Run(external, internalRoot);

            Assert.That(File.Exists(Path.Combine(external, "compass-capture")), Is.True);
            Assert.That(File.Exists(Path.Combine(external, "compass-autoplay")), Is.True);
            Assert.That(Read(Path.Combine(external, "Unity"), "cache.bin"), Is.EqualTo("cache"));
            Assert.That(File.Exists(Path.Combine(internalRoot, "compass-capture")), Is.False);
            Assert.That(File.Exists(Path.Combine(internalRoot, "compass-autoplay")), Is.False);
            Assert.That(Directory.Exists(Path.Combine(internalRoot, "Unity")), Is.False);
        }

        [Test]
        public void A_later_external_save_folder_is_not_read_again_once_the_internal_one_has_the_file()
        {
            Write(ExternalSave, "progress.json", "moved");
            SaveFolderMove.Run(external, internalRoot);
            Assert.That(Directory.Exists(ExternalSave), Is.False);

            Write(ExternalSave, "progress.json", "edited later");
            var later = SaveFolderMove.Run(external, internalRoot);

            Assert.That(Read(InternalSave, "progress.json"), Is.EqualTo("moved"));
            Assert.That(later.KeptExternal, Is.EqualTo(new[] { "progress.json" }));
        }

        [Test]
        public void Keeps_the_external_folder_when_it_holds_a_sub_folder()
        {
            Write(ExternalSave, "progress.json", "external");
            Write(Path.Combine(ExternalSave, "nested"), "x.json", "nested");

            var result = SaveFolderMove.Run(external, internalRoot);

            Assert.That(Read(InternalSave, "progress.json"), Is.EqualTo("external"));
            Assert.That(result.ExternalFolderRemoved, Is.False);
            Assert.That(Read(Path.Combine(ExternalSave, "nested"), "x.json"), Is.EqualTo("nested"));
            Assert.That(Directory.Exists(Path.Combine(InternalSave, "nested")), Is.False);
        }

        [Test]
        public void A_copy_that_fails_deletes_no_external_file_and_leaves_no_partial_internal_file()
        {
            Write(ExternalSave, "a.json", "first");
            Write(ExternalSave, "b.json", "second");
            Directory.CreateDirectory(Path.Combine(InternalSave, "b.json.move"));

            Assert.That(() => SaveFolderMove.Run(external, internalRoot), Throws.InstanceOf<IOException>().Or.InstanceOf<UnauthorizedAccessException>());

            Assert.That(Read(ExternalSave, "a.json"), Is.EqualTo("first"));
            Assert.That(Read(ExternalSave, "b.json"), Is.EqualTo("second"));
            Assert.That(File.Exists(Path.Combine(InternalSave, "b.json")), Is.False);
        }

        [Test]
        public void A_run_after_a_failed_one_finishes_the_move()
        {
            Write(ExternalSave, "a.json", "first");
            Write(ExternalSave, "b.json", "second");
            var blocker = Path.Combine(InternalSave, "b.json.move");
            Directory.CreateDirectory(blocker);
            Assert.That(() => SaveFolderMove.Run(external, internalRoot), Throws.Exception);
            Directory.Delete(blocker);

            var result = SaveFolderMove.Run(external, internalRoot);

            Assert.That(result.KeptExternal, Is.Empty);
            Assert.That(result.ExternalFolderRemoved, Is.True);
            Assert.That(Read(InternalSave, "a.json"), Is.EqualTo("first"));
            Assert.That(Read(InternalSave, "b.json"), Is.EqualTo("second"));
            Assert.That(File.Exists(Path.Combine(InternalSave, "b.json.move")), Is.False);
        }
    }
}
