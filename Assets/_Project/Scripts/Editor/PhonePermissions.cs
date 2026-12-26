using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

namespace Drawdown.EditorTools
{
    /// <summary>The game on a phone may listen when the player wants it to. So the phone itself makes sure that nothing it hears can go anywhere: the game has no way into the internet.</summary>
    public class PhonePermissions : IPostGenerateGradleAndroidProject
    {
        const string Internet = "android.permission.INTERNET";
        static readonly XNamespace Android = "http://schemas.android.com/apk/res/android", Tools = "http://schemas.android.com/tools";

        public int callbackOrder => 100;

        /// <summary>Unity asks for the internet as soon as any part of a program could use it. The outermost page has the last word.</summary>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string page = Path.Combine(path, "..", "launcher", "src", "main", "AndroidManifest.xml");
            File.WriteAllText(page, WithoutInternet(File.ReadAllText(page)));
        }

        public static string WithoutInternet(string page)
        {
            var manifest = XDocument.Parse(page);
            manifest.Root.SetAttributeValue(XNamespace.Xmlns + "tools", Tools.NamespaceName);
            manifest.Root.Elements("uses-permission").Where(p => (string)p.Attribute(Android + "name") == Internet).Remove();
            manifest.Root.AddFirst(new XElement("uses-permission", new XAttribute(Android + "name", Internet), new XAttribute(Tools + "node", "remove")));
            return manifest.Declaration + "\n" + manifest;
        }
    }
}
