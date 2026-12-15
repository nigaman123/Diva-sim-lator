#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-click importer for the pinned, permissively licensed environment assets.
/// Run from Tools > Keko Simulator > Download and Import Ready Assets.
/// </summary>
public static class KekoReadyAssetSetup
{
    [MenuItem("Tools/Keko Simulator/Download and Import Ready Assets")]
    public static void DownloadAndImport()
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string repositoryRoot = Directory.GetParent(projectRoot).FullName;
        string downloader = Path.Combine(projectRoot, "Tools", "download_cc0_assets.py");

        if (!File.Exists(downloader))
        {
            EditorUtility.DisplayDialog("Keko Simulator", "Asset downloader not found:\n" + downloader, "OK");
            return;
        }

        EditorUtility.DisplayProgressBar("Keko Simulator", "Downloading ready-made city, building, texture and UI assets...", 0.15f);
        try
        {
            string output;
            string error;
            int exitCode;
            if (!RunPython("python", downloader, repositoryRoot, out output, out error, out exitCode))
            {
                if (!RunPython("python3", downloader, repositoryRoot, out output, out error, out exitCode))
                    throw new InvalidOperationException("Python 3 was not found. Install Python 3 and retry.\n" + error);
            }

            if (exitCode != 0)
                throw new InvalidOperationException("Asset download failed (exit " + exitCode + ").\n" + error + "\n" + output);

            EditorUtility.DisplayProgressBar("Keko Simulator", "Importing FBX models and textures into Unity...", 0.8f);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject[] city = Resources.LoadAll<GameObject>("Environment/City");
            GameObject[] modular = Resources.LoadAll<GameObject>("Environment/Modular");
            int imported = city.Length + modular.Length;
            if (imported < 20)
                throw new InvalidOperationException("Unity imported only " + imported + " building prefabs. Check the Console and FBX import errors.");

            UnityEngine.Debug.Log("KEKO READY ASSETS: imported " + city.Length + " suburban city prefabs and " + modular.Length + " modular building prefabs.\n" + output);
            EditorUtility.DisplayDialog("Keko Simulator",
                "Ready-made assets downloaded and imported.\n\nCity prefabs: " + city.Length +
                "\nModular building prefabs: " + modular.Length +
                "\n\nThe existing city builder can now load these FBX models instead of its fallback building blocks.",
                "OK");
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogError("Keko asset setup failed: " + ex);
            EditorUtility.DisplayDialog("Keko Simulator - Asset Setup Failed", ex.Message, "OK");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    static bool RunPython(string executable, string script, string workingDirectory,
        out string output, out string error, out int exitCode)
    {
        output = "";
        error = "";
        exitCode = -1;
        try
        {
            System.Diagnostics.ProcessStartInfo info = new System.Diagnostics.ProcessStartInfo();
            info.FileName = executable;
            info.Arguments = "-u \"" + script + "\"";
            info.WorkingDirectory = workingDirectory;
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;

            using (System.Diagnostics.Process process = new System.Diagnostics.Process())
            {
                process.StartInfo = info;
                StringBuilder stdout = new StringBuilder();
                StringBuilder stderr = new StringBuilder();
                process.OutputDataReceived += (sender, args) => { if (args.Data != null) stdout.AppendLine(args.Data); };
                process.ErrorDataReceived += (sender, args) => { if (args.Data != null) stderr.AppendLine(args.Data); };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();
                process.WaitForExit();
                output = stdout.ToString();
                error = stderr.ToString();
                exitCode = process.ExitCode;
                return true;
            }
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
#endif
