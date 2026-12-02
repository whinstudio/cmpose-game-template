#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;

namespace Kturker.UnityBase.Core.Save
{
    // Android keeps app data in internal storage (Player Settings: AndroidPreferredDataLocation ForceInternal), so
    // persistentDataPath is Context.getFilesDir(). Builds made before that setting kept their saves in
    // getExternalFilesDir(null)/save: on the first launch after the update SaveFolderMove moves them across, before any
    // scope builds the save store. External storage not mounted, or both folders the same: nothing to do. Any error is
    // logged without paths and the store simply uses the internal folder. The editor and iOS never compile this file.
    internal static class AndroidSaveFolderStartup
    {
        private const string Marker = "CMPOSE_SAVE_MOVE";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void MoveExternalSaves()
        {
            try
            {
                var external = ExternalFilesDir();
                if (string.IsNullOrEmpty(external)) return;
                var result = SaveFolderMove.Run(external, Application.persistentDataPath);
                if (result.Moved > 0 || result.KeptExternal.Count > 0)
                    Debug.Log($"{Marker} moved={result.Moved} kept={result.KeptExternal.Count}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[UnityBase] {Marker} failed={e.GetType().Name}");
            }
        }

        // currentActivity.getExternalFilesDir(null).getAbsolutePath(), or null when external storage is not mounted.
        // Raw JNI because the argument is a null String, which AndroidJavaObject.Call cannot type.
        private static string ExternalFilesDir()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            if (activity == null) return null;
            var method = AndroidJNI.GetMethodID(activity.GetRawClass(), "getExternalFilesDir", "(Ljava/lang/String;)Ljava/io/File;");
            ThrowOnJavaException();
            var file = AndroidJNI.CallObjectMethod(activity.GetRawObject(), method, new[] { new jvalue { l = IntPtr.Zero } });
            ThrowOnJavaException();
            if (file == IntPtr.Zero) return null;
            var fileClass = AndroidJNI.GetObjectClass(file);
            try
            {
                var path = AndroidJNI.GetMethodID(fileClass, "getAbsolutePath", "()Ljava/lang/String;");
                ThrowOnJavaException();
                var text = AndroidJNI.CallStringMethod(file, path, Array.Empty<jvalue>());
                ThrowOnJavaException();
                return text;
            }
            finally
            {
                AndroidJNI.DeleteLocalRef(fileClass);
                AndroidJNI.DeleteLocalRef(file);
            }
        }

        private static void ThrowOnJavaException()
        {
            var exception = AndroidJNI.ExceptionOccurred();
            if (exception == IntPtr.Zero) return;
            AndroidJNI.ExceptionClear();
            AndroidJNI.DeleteLocalRef(exception);
            throw new InvalidOperationException("java exception");
        }
    }
}
#endif
