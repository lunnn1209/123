using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;

namespace MarsDiner.EditorTools
{
    /// <summary>
    /// v0.79：一次換掉整批圖片。把 ArtPack.zip（Tools/art/build.py --pack 產生）放在專案資料夾的最外層，
    /// 執行選單 Mars Diner → Import Art Pack，圖片會蓋進 Resources，清單 remove.txt 上的舊圖會刪掉。
    /// </summary>
    public static class ArtPack
    {
        const string Root = "Assets/MarsDiner/Resources/";
        static string Zip { get { return Path.Combine(Path.GetDirectoryName(Application.dataPath), "ArtPack.zip"); } }

        [MenuItem("Mars Diner/Import Art Pack", true)]
        static bool Can() { return !EditorApplication.isPlaying && File.Exists(Zip); }

        [MenuItem("Mars Diner/Import Art Pack", false, 60)]
        public static void Import()
        {
            int n = 0;
            var gone = new List<string>();
            using (var fs = File.OpenRead(Zip))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
                foreach (var e in zip.Entries)
                {
                    if (e.FullName.EndsWith("/") || e.FullName.Contains("..")) continue;
                    if (e.FullName == "remove.txt")
                    {
                        using (var r = new StreamReader(e.Open())) foreach (var s in r.ReadToEnd().Split('\n')) if (s.Trim() != "") gone.Add(s.Trim());
                        continue;
                    }
                    string path = Path.Combine(Root, e.FullName);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using (var src = e.Open()) using (var dst = File.Create(path)) src.CopyTo(dst);
                    n++;
                }
            foreach (var g in gone) if (!g.Contains("..")) AssetDatabase.DeleteAsset(Root + g);
            File.Delete(Zip);
            AssetDatabase.Refresh();
            Debug.Log("[MarsDiner] 圖片包：換了 " + n + " 個檔案，刪掉 " + gone.Count + " 張用不到的舊圖。");
        }
    }
}
