// VambraceJP.cs — Vambrace: Cold Soul 日本語化パッチ（BepInEx 5 プラグイン）
//
// ゲームのデータベース（StreamingAssets\IcenaireDB.db）には公式の日本語訳（*_Jpn テーブル）が
// 入っていますが、言語一覧（LanguageData テーブル）に日本語の行が無いため選べません。
// このプラグインは DB を書き換えずに次のことを行います。
//   1. Options → Language の一覧に「日本語」（Language_Value = "Jpn"）を追加する
//   2. 日本語選択時のフォントとして BIZ UDPGothic の SDF フォントを渡す
//      （ゲームの TextMeshPro は旧版で動的フォント非対応のため、作成済みの SDF アトラス
//        BIZUDPGothic-Regular.sdf.bytes を読み込んで TMP_FontAsset を組み立てる）
//   3. ゲームの各フォントのフォールバックにも登録し、フォント指定が漏れた場所の □ 化を防ぐ
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace VambraceJP
{
    [BepInPlugin(Guid, "Vambrace Cold Soul JP", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "jp.ilovering.vambracejp";
        public const string Version = "1.0.0";
        public const string LangValue = "Jpn";
        public const string FontKey = "VambraceJP_BIZUDPGothic";

        internal static Plugin Instance;
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> AutoSelectOnJapaneseOS;
        internal static ConfigEntry<bool> AddAsFallback;

        void Awake()
        {
            Instance = this;
            Log = Logger;
            AutoSelectOnJapaneseOS = Config.Bind("General", "AutoSelectOnJapaneseOS", true,
                "初回起動時（言語をまだ選んでいないとき）、Windows が日本語なら日本語を既定にする");
            AddAsFallback = Config.Bind("Font", "AddAsFallback", true,
                "ゲームの全フォントのフォールバックに BIZ UDPGothic を登録する（フォント指定が漏れた場所の □ 化を防ぐ）");
            try
            {
                var h = new Harmony(Guid);
                h.PatchAll(typeof(Patches.GetFontPatch));
                Patches.Apply(h);
                int count = 0;
                foreach (var m in h.GetPatchedMethods()) { count++; Log.LogDebug("patched: " + m.DeclaringType + "." + m.Name); }
                Log.LogInfo("パッチを適用しました（" + count + " 箇所）");
            }
            catch (Exception e)
            {
                Log.LogError("パッチの適用に失敗しました: " + e);
            }
            // BepInEx の管理オブジェクトはゲームに破棄されることがあるため、専用の GameObject で処理を回す
            var go = new GameObject("VambraceJP_Runner");
            go.hideFlags = HideFlags.HideAndDontSave;
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
        }

        internal static LanguageData MakeJapaneseRow()
        {
            var d = new LanguageData();
            d.Language_ID = "JAPANESE";
            d.Language_Value = LangValue;
            d.Language_Text_ID = "S_Language_6"; // DB に「日本語」として登録済み
            d.Font_Type_1 = FontKey;
            d.Font_Type_2 = FontKey;
            d.Font_Type_3 = FontKey;
            return d;
        }
    }

    public class Runner : MonoBehaviour
    {
        float next;

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1.5f;
            if (!Plugin.AddAsFallback.Value) return;
            var jp = JpFont.Get();
            if (ReferenceEquals(jp, null)) return;
            foreach (var fa in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (fa == null || ReferenceEquals(fa, jp)) continue;
                if (fa.fallbackFontAssets == null) fa.fallbackFontAssets = new List<TMP_FontAsset>();
                if (!fa.fallbackFontAssets.Contains(jp)) fa.fallbackFontAssets.Add(jp);
            }
        }
    }

    internal static class JpFont
    {
        const string FileName = "BIZUDPGothic-Regular.sdf.bytes";
        const string BaseFont = "Font/berylium.regular";
        static TMP_FontAsset font;
        static bool failed;

        public static TMP_FontAsset Get()
        {
            if (!ReferenceEquals(font, null) && font != null) return font;
            if (failed) return null;
            try
            {
                font = Create();
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogError("日本語フォントの作成に失敗しました: " + e);
            }
            return font;
        }

        static TMP_FontAsset Create()
        {
            string dir = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
            string path = Path.Combine(dir, FileName);
            using (var fs = File.OpenRead(path))
            using (var gz = new GZipStream(fs, CompressionMode.Decompress))
            using (var br = new BinaryReader(gz))
            {
                if (Encoding.ASCII.GetString(br.ReadBytes(4)) != "VSDF" || br.ReadInt32() != 1)
                    throw new IOException("フォントファイルの形式が違います: " + path);
                string family = Encoding.UTF8.GetString(br.ReadBytes(br.ReadInt32()));
                var f = new float[14];
                for (int i = 0; i < f.Length; i++) f[i] = br.ReadSingle();
                int atlasW = (int)f[12], atlasH = (int)f[13];

                var fi = new FaceInfo();
                fi.Name = family;
                fi.PointSize = f[0];
                fi.Scale = 1f;
                fi.LineHeight = f[1];
                fi.Baseline = 0f;
                fi.Ascender = f[2];
                fi.Descender = f[3];
                fi.CapHeight = f[4];
                fi.CenterLine = 0f;
                fi.Underline = f[5];
                fi.UnderlineThickness = f[6];
                fi.strikethrough = f[7];
                fi.strikethroughThickness = f[6];
                fi.SuperscriptOffset = f[8];
                fi.SubscriptOffset = f[9];
                fi.SubSize = 0.5f;
                fi.TabWidth = f[10];
                fi.Padding = f[11];
                fi.AtlasWidth = atlasW;
                fi.AtlasHeight = atlasH;

                int n = br.ReadInt32();
                var glyphs = new TMP_Glyph[n];
                for (int i = 0; i < n; i++)
                {
                    var g = new TMP_Glyph();
                    g.id = br.ReadInt32();
                    g.x = br.ReadSingle(); g.y = br.ReadSingle();
                    g.width = br.ReadSingle(); g.height = br.ReadSingle();
                    g.xOffset = br.ReadSingle(); g.yOffset = br.ReadSingle();
                    g.xAdvance = br.ReadSingle();
                    g.scale = 1f;
                    glyphs[i] = g;
                }
                fi.CharacterCount = n;

                byte[] pixels = br.ReadBytes(atlasW * atlasH);
                var tex = new Texture2D(atlasW, atlasH, TextureFormat.Alpha8, false, true);
                tex.name = family + " Atlas";
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.LoadRawTextureData(pixels);
                tex.Apply(false, true); // GPU に送ってメモリ上のコピーは捨てる
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;

                var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
                fa.name = family + " SDF (VambraceJP)";
                fa.hideFlags = HideFlags.DontUnloadUnusedAsset;
                fa.fontAssetType = TMP_FontAsset.FontAssetTypes.SDF;
                fa.AddFaceInfo(fi);
                fa.AddGlyphInfo(glyphs);
                fa.AddKerningInfo(new KerningTable());
                fa.atlas = tex;
                fa.material = MakeMaterial(tex, fi.Padding, fa.name);
                fa.fallbackFontAssets = new List<TMP_FontAsset>();
                fa.hashCode = TMP_TextUtilities.GetSimpleHashCode(fa.name);
                fa.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(fa.material.name);
                fa.ReadFontDefinition();
                Plugin.Log.LogInfo(string.Format("日本語フォントを作成しました: {0}（{1} 文字, {2}x{3}）", family, n, atlasW, atlasH));
                return fa;
            }
        }

        static Material MakeMaterial(Texture2D tex, float padding, string name)
        {
            // ゲームの英語フォントのマテリアルを複製して、見た目の設定（シェーダー等）を合わせる
            Material mat = null;
            var baseFont = Resources.Load<TMP_FontAsset>(BaseFont);
            if (baseFont != null && baseFont.material != null) mat = new Material(baseFont.material);
            if (mat == null)
            {
                var sh = Shader.Find("TextMeshPro/Distance Field");
                if (sh == null) sh = Shader.Find("TextMeshPro/Mobile/Distance Field");
                mat = new Material(sh);
            }
            mat.name = name + " Material";
            mat.hideFlags = HideFlags.DontUnloadUnusedAsset;
            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_TextureWidth", tex.width);
            mat.SetFloat("_TextureHeight", tex.height);
            mat.SetFloat("_GradientScale", padding + 1f);
            mat.SetFloat("_WeightNormal", 0f);
            mat.SetFloat("_WeightBold", 0.5f);
            ShaderUtilities.UpdateShaderRatios(mat);
            return mat;
        }
    }

    internal static class Patches
    {
        // HarmonyX の PatchAll はクラス単位の属性しか拾わないため、ここで個別に当てる
        internal static void Apply(Harmony h)
        {
            Post(h, typeof(DBManager), "GetAllLanguageDatas", "GetAllLanguageDatas_Postfix");
            Post(h, typeof(OptionsUI), "ShowProcess", "OptionsUI_ShowProcess_Postfix");
            Post(h, typeof(DBManager), "GetLanguageDataByApplicationManagerLanguage", "GetLanguageDataByApplicationManagerLanguage_Postfix");
            Post(h, typeof(DBManager), "GetDefaultLanguageData", "GetDefaultLanguageData_Postfix");
        }

        static void Post(Harmony h, Type type, string method, string postfix)
        {
            var original = AccessTools.Method(type, method);
            if (original == null) { Plugin.Log.LogError("メソッドが見つかりません: " + type + "." + method); return; }
            h.Patch(original, null, new HarmonyMethod(AccessTools.Method(typeof(Patches), postfix)));
        }

        static bool IsJapanese(List<LanguageData> list)
        {
            foreach (var d in list) if (d != null && d.Language_Value == Plugin.LangValue) return true;
            return false;
        }

        // 言語一覧（Options の Language）に日本語を追加。末尾に足すので既存言語の並び（番号）は変わらない
        static void GetAllLanguageDatas_Postfix(ref List<LanguageData> __result)
        {
            if (__result == null) __result = new List<LanguageData>();
            if (!IsJapanese(__result)) __result.Add(Plugin.MakeJapaneseRow());
        }

        // GetAllLanguageDatas は小さいメソッドなので Mono にインライン化されてパッチが効かないことがある。
        // Options 画面を開いたときに、一覧に日本語が無ければここで足す
        static void OptionsUI_ShowProcess_Postfix(OptionsUI __instance)
        {
            try
            {
                var tr = Traverse.Create(__instance);
                var list = tr.Field("languageDataList").GetValue<List<LanguageData>>();
                if (list == null) return;
                if (!IsJapanese(list)) list.Add(Plugin.MakeJapaneseRow());
                if (ApplicationManager.language == Plugin.LangValue)
                {
                    int idx = list.FindIndex(d => d != null && d.Language_Value == Plugin.LangValue);
                    if (tr.Field("languageIdx").GetValue<int>() != idx)
                    {
                        tr.Field("languageIdx").SetValue(idx);
                        tr.Method("SetValue").GetValue();
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("言語一覧の更新に失敗しました: " + e);
            }
        }

        // 起動時に保存済みの言語（"Jpn"）から言語データを引くとき
        static void GetLanguageDataByApplicationManagerLanguage_Postfix(ref LanguageData __result)
        {
            if (__result == null && ApplicationManager.language == Plugin.LangValue)
                __result = Plugin.MakeJapaneseRow();
        }

        // 初回起動時の既定言語（Windows が日本語なら日本語）
        static void GetDefaultLanguageData_Postfix(ref LanguageData __result)
        {
            if (Plugin.AutoSelectOnJapaneseOS.Value && Application.systemLanguage == SystemLanguage.Japanese)
                __result = Plugin.MakeJapaneseRow();
        }

        // Resources.Load("Font/" + name) の代わりに BIZ UDPGothic を返す
        [HarmonyPatch]
        internal static class GetFontPatch
        {
            static MethodBase TargetMethod()
            {
                return AccessTools.Method(AccessTools.TypeByName("SettingManager+ResourcesSetting"), "GetFont");
            }

            static bool Prefix(string fontName, ref TMP_FontAsset __result)
            {
                if (fontName != Plugin.FontKey) return true;
                __result = JpFont.Get();
                if (__result == null)
                {
                    // 作成に失敗したときはゲーム標準フォントで表示を続ける
                    __result = Resources.Load<TMP_FontAsset>("Font/berylium.regular");
                }
                return false;
            }
        }
    }
}
