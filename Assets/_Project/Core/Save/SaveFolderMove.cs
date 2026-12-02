using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Kturker.UnityBase.Core.Save
{
    // Moves the files of <from>/save into <to>/save once (Android: from the app's external files folder of older builds
    // into the internal one). Only the files directly in save/ move; nothing else of <from> is touched. An internal file
    // is never replaced: when it differs, the external copy stays where it is and is listed in KeptExternal (it is
    // never read again). Each file is copied to <name>.move, checked (same size), then renamed, so a run that stops
    // half way leaves no partial save; the external files are deleted only after every file was copied and checked,
    // then the external save/ folder when it is empty. Running it again finishes a stopped run and is otherwise a
    // no-op. Throws the IOException (or UnauthorizedAccessException) of a failed step; the caller logs it.
    public static class SaveFolderMove
    {
        public const string FolderName = "save";
        private const string Partial = ".move";

        public sealed class Result
        {
            public static readonly Result Nothing = new Result(0, Array.Empty<string>(), false);

            public Result(int moved, IReadOnlyList<string> keptExternal, bool externalFolderRemoved)
            {
                Moved = moved;
                KeptExternal = keptExternal;
                ExternalFolderRemoved = externalFolderRemoved;
            }

            // Files now in the internal folder (copied, or already there with the same content)
            public int Moved { get; }

            // File names left in the external folder because the internal folder has a different file of that name
            public IReadOnlyList<string> KeptExternal { get; }

            public bool ExternalFolderRemoved { get; }
        }

        public static Result Run(string from, string to)
        {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to)) return Result.Nothing;
            var source = Path.Combine(from, FolderName);
            var target = Path.Combine(to, FolderName);
            if (!Directory.Exists(source) || SamePath(source, target)) return Result.Nothing;

            var names = Directory.GetFiles(source).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToList();
            var moved = new List<string>();
            var kept = new List<string>();
            Directory.CreateDirectory(target);
            foreach (var name in names)
            {
                var external = Path.Combine(source, name);
                var destination = Path.Combine(target, name);
                if (File.Exists(destination))
                {
                    if (SameContent(external, destination)) moved.Add(name);
                    else kept.Add(name);
                    continue;
                }
                var partial = destination + Partial;
                File.Copy(external, partial, true);
                if (new FileInfo(partial).Length != new FileInfo(external).Length)
                {
                    File.Delete(partial);
                    throw new IOException("save file copy has a different size");
                }
                File.Move(partial, destination);
                moved.Add(name);
            }

            foreach (var name in moved) File.Delete(Path.Combine(source, name));
            var removed = !Directory.EnumerateFileSystemEntries(source).Any();
            if (removed) Directory.Delete(source);
            return new Result(moved.Count, kept, removed);
        }

        private static bool SamePath(string a, string b) =>
            string.Equals(Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar), StringComparison.Ordinal);

        private static bool SameContent(string a, string b)
        {
            var first = new FileInfo(a);
            var second = new FileInfo(b);
            return first.Length == second.Length && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
        }
    }
}
