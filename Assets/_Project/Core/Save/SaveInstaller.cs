using System.IO;
using Kturker.UnityBase.Core.Domain;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Kturker.UnityBase.Core.Save
{
    // saveSystem flag: files under <persistentDataPath>/save. That folder is shared by every copy of the template on a
    // machine (same company and product name), so tests never read or write it: a test run points the stores it builds at
    // a folder of its own (UseFolderForTests, set by the EditMode and PlayMode assemblies' SaveFolderSetUp)
    public sealed class SaveInstaller : IInstaller
    {
        private static string testFolder;

        // Where the store reads and writes its files
        public static string Folder => testFolder ?? Path.Combine(Application.persistentDataPath, "save");

        // Stores built from now on use folder (null: the real save folder again)
        public static void UseFolderForTests(string folder) => testFolder = folder;

        public void Install(IContainerBuilder builder)
        {
            builder.Register<IFileSystem, SystemFileSystem>(Lifetime.Singleton);
            builder.Register<ISaveStore>(resolver => new FileSaveStore(resolver.Resolve<IFileSystem>(), Folder,
                resolver.Resolve<ILog>()), Lifetime.Singleton);
        }
    }
}
