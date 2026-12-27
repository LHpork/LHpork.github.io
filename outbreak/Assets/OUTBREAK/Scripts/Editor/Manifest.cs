using System.IO;
using System.Linq;
using System.Xml;
using UnityEditor.Android;

namespace Outbreak.EditorTools
{
    /// <summary>What the app tells the headset about itself, beyond what Unity and OpenXR already say.</summary>
    public sealed class Manifest : IPostGenerateGradleAndroidProject
    {
        const string Android = "http://schemas.android.com/apk/res/android"; public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src/main/AndroidManifest.xml"); var d = new XmlDocument(); d.Load(file); XmlElement root = d.DocumentElement;
            Say(d, root, "uses-permission", "android.permission.INTERNET"); Say(d, root, "uses-permission", "android.permission.ACCESS_NETWORK_STATE"); Say(d, root, "uses-permission", "android.permission.CHANGE_WIFI_MULTICAST_STATE"); Say(d, root, "uses-permission", "android.permission.RECORD_AUDIO"); Say(d, root, "uses-feature", "android.hardware.microphone").SetAttribute("required", Android, "false");      // it can be played without a microphone
            var app = (XmlElement)root.SelectSingleNode("application"); if (app != null) app.SetAttribute("allowBackup", Android, "false"); d.Save(file);
        }
        static XmlElement Say(XmlDocument d, XmlElement root, string tag, string name)
        {
            XmlElement e = root.ChildNodes.OfType<XmlElement>().FirstOrDefault(x => x.Name == tag && x.GetAttribute("name", Android) == name); if (e != null) return e; e = d.CreateElement(tag); e.SetAttribute("name", Android, name); root.AppendChild(e); return e;
        }
    }
}
