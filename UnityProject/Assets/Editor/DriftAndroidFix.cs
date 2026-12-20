#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;
using UnityEngine;

public class DriftAndroidFix : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => int.MaxValue;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string p = Path.GetFullPath(
            Path.Combine(path, "..", "gradle.properties"));

        File.AppendAllText(p,
            "\nandroid.uniquePackageNames=false\n");

        Debug.Log("Drift Pulse Android fix applied");
    }
}
#endif
