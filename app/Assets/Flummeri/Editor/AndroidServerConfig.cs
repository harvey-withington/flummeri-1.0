using System.IO;
using System.Xml;
using Flummeri.Core.Servers;
using Flummeri.Platform;
using UnityEditor.Android;
using UnityEngine;

namespace Flummeri.Editor
{
    /// <summary>
    /// Puts the private server list into the Android build, never into the
    /// repo: copies plan/build/flummeri-servers.json into the APK's assets.
    /// Writes a network security config that allows plain HTTP to any host,
    /// since home Jellyfin servers are mostly plain HTTP and the user adds
    /// their own (decision 0006). Without the file the app builds fine,
    /// offering no servers until one is added.
    /// </summary>
    public sealed class AndroidServerConfig : IPostGenerateGradleAndroidProject
    {
        const string ConfigName = "network_security_config";
        const string AndroidNs = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var planFile = Path.GetFullPath(Path.Combine(Application.dataPath, "..", BundledServers.PlanPath));
            var json = File.Exists(planFile) ? File.ReadAllText(planFile) : null;
            var servers = KnownServers.Parse(json);

            var assets = Path.Combine(path, "src", "main", "assets");
            Directory.CreateDirectory(assets);
            var bundled = Path.Combine(assets, KnownServers.FileName);
            if (servers.Count > 0)
            {
                File.WriteAllText(bundled, json);
            }
            else
            {
                File.Delete(bundled);
                Debug.LogWarning($"[FLUMMERI] No servers in {BundledServers.PlanPath}; this build will offer none.");
            }

            var xmlFolder = Path.Combine(path, "src", "main", "res", "xml");
            Directory.CreateDirectory(xmlFolder);
            File.WriteAllText(Path.Combine(xmlFolder, ConfigName + ".xml"), SecurityConfig);
            PointManifestAtConfig(Path.Combine(path, "src", "main", "AndroidManifest.xml"));
            Debug.Log($"[FLUMMERI] Bundled {servers.Count} server(s).");
        }

        const string SecurityConfig = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<network-security-config>\n"
            + "  <base-config cleartextTrafficPermitted=\"true\" />\n"
            + "</network-security-config>\n";

        static void PointManifestAtConfig(string manifestPath)
        {
            var manifest = new XmlDocument();
            manifest.Load(manifestPath);
            var application = (XmlElement)manifest.SelectSingleNode("/manifest/application")!;
            application.SetAttribute("networkSecurityConfig", AndroidNs, "@xml/" + ConfigName);
            application.RemoveAttribute("usesCleartextTraffic", AndroidNs);
            manifest.Save(manifestPath);
        }
    }
}
