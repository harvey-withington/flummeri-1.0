using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace Flummeri.Editor
{
    /// <summary>
    /// Declares the Quest system keyboard in the Android manifest, so a text
    /// field (library search) brings up Meta's keyboard over the app. Without
    /// it, Horizon OS opens no keyboard at all.
    /// </summary>
    public sealed class AndroidSystemKeyboard : IPostGenerateGradleAndroidProject
    {
        const string Feature = "oculus.software.overlay_keyboard";
        const string AndroidNs = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 1;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            var manifest = new XmlDocument();
            manifest.Load(manifestPath);
            var root = manifest.DocumentElement!;
            foreach (XmlElement existing in root.GetElementsByTagName("uses-feature"))
            {
                if (existing.GetAttribute("name", AndroidNs) == Feature)
                {
                    return;
                }
            }

            var feature = manifest.CreateElement("uses-feature");
            feature.SetAttribute("name", AndroidNs, Feature);
            feature.SetAttribute("required", AndroidNs, "false");
            root.AppendChild(feature);
            manifest.Save(manifestPath);
        }
    }
}
