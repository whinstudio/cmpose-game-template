using System;
using System.IO;
using Kturker.UnityBase.Core.Save;
using NUnit.Framework;

// Every test of this assembly saves into a folder of its own, never the real save folder
// (<persistentDataPath>/save, shared by every copy of the template on the machine: a copy with another save version
// would break this run, and this run would leave files in theirs). Removed with the saveSystem flag (.cmpose/flags.json).
[SetUpFixture]
public sealed class PlayModeSaveFolderSetUp
{
    private string folder;

    [OneTimeSetUp]
    public void UseOwnSaveFolder()
    {
        folder = Path.Combine(Path.GetTempPath(), "cmpose-playmode-save-" + Guid.NewGuid().ToString("N"));
        SaveInstaller.UseFolderForTests(folder);
    }

    [OneTimeTearDown]
    public void DropSaveFolder()
    {
        SaveInstaller.UseFolderForTests(null);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }
}
