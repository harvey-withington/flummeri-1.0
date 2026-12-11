using System.IO;
using System.Linq;
using System.Security;
using System.Xml;
using Flummeri.Core.Servers;
using Flummeri.Platform;
using UnityEditor.Android;
using UnityEngine;

namespace Flummeri.Editor
{
    /// <summary>
    /// Puts the private server list into the Android build, never into the
    /// repo: copies plan/build/flummeri-servers.json into the APK's assets and
    /// writes a network security config that allows plain HTTP to those hosts
    /// only (the server is LAN / Tailscale and HTTP). Without the file the app
    /// builds fine, with no servers and no cleartext hosts.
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
            var hosts = KnownServers.CleartextHosts(servers);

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
            File.WriteAllText(Path.Combine(xmlFolder, ConfigName + ".xml"), SecurityConfig(hosts));
            PointManifestAtConfig(Path.Combine(path, "src", "main", "AndroidManifest.xml"));
            Debug.Log($"[FLUMMERI] Bundled {servers.Count} server(s); cleartext allowed to {hosts.Count} host(s).");
        }

        static string SecurityConfig(System.Collections.Generic.IEnumerable<string> hosts)
        {
            var domains = string.Concat(hosts.Select(h => $"\n    <domain includeSubdomains=\"false\">{SecurityElement.Escape(h)}</domain>"));
            var cleartext = domains.Length == 0 ? string.Empty
                : $"\n  <domain-config cleartextTrafficPermitted=\"true\">{domains}\n  </domain-config>";
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<network-security-config>\n"
                + "  <base-config cleartextTrafficPermitted=\"false\" />"
                + cleartext
                + "\n</network-security-config>\n";
        }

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
