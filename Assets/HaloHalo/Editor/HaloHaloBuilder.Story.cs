using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaloHaloRush.EditorTools
{
    public static partial class HaloHaloBuilder
    {
        public const string Coin1Prefab = PrefabsDir + "/Coin_1Piso.prefab";
        public const string Coin5Prefab = PrefabsDir + "/Coin_5Piso.prefab";
        const string FontsDir = Root + "/Fonts";
        const string PesoFontPath = FontsDir + "/PesoFallback SDF.asset";
        public const string MessengerNena = "Aling Nena";
        public const string MessengerTito = "Tito Berto";

        [MenuItem("Halo-Halo Rush/Rebuild Coins, Messages and Peso Font", priority = 31)]
        public static void RebuildStoryAssets()
        {
            EnsurePesoFont();
            EnsureCoinPrefabs(true);
            WriteMessages();
        }

        public static void EnsurePesoFont()
        {
            var assets = AssetDatabase.LoadAssetAtPath<GameAssets>(ResourcesDir + "/HaloHaloAssets.asset");
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PesoFontPath);
            if (!fallback)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
                if (!font) return;
                if (!AssetDatabase.IsValidFolder(FontsDir)) AssetDatabase.CreateFolder(Root, "Fonts");
                fallback = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic, true);
                fallback.name = "PesoFallback SDF";
                AssetDatabase.CreateAsset(fallback, PesoFontPath);
                fallback.TryAddCharacters("₱0123456789 ");
                if (fallback.atlasTextures != null)
                    foreach (var atlas in fallback.atlasTextures)
                        if (atlas && !AssetDatabase.Contains(atlas))
                        {
                            atlas.name = "PesoFallback Atlas";
                            AssetDatabase.AddObjectToAsset(atlas, fallback);
                        }
                if (fallback.material && !AssetDatabase.Contains(fallback.material))
                {
                    fallback.material.name = "PesoFallback Material";
                    AssetDatabase.AddObjectToAsset(fallback.material, fallback);
                }
                EditorUtility.SetDirty(fallback);
            }
            var targets = new List<TMP_FontAsset>();
            if (assets && assets.titleFont) targets.Add(assets.titleFont);
            if (assets && assets.bodyFont) targets.Add(assets.bodyFont);
            if (TMP_Settings.defaultFontAsset) targets.Add(TMP_Settings.defaultFontAsset);
            foreach (var target in targets)
            {
                if (target.fallbackFontAssetTable == null) target.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!target.fallbackFontAssetTable.Contains(fallback)) target.fallbackFontAssetTable.Add(fallback);
                EditorUtility.SetDirty(target);
            }
            AssetDatabase.SaveAssets();
        }

        static Material CoinMaterial(string name, Color color, float metallic, float smoothness, Color emission, bool transparent = false)
        {
            var existing = M(name);
            if (existing && !transparent) return existing;
            if (transparent)
            {
                var t = Transparent(name, color, 0.2f);
                t.SetColor("_EmissionColor", emission);
                t.EnableKeyword("_EMISSION");
                return t;
            }
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetColor("_EmissionColor", emission);
            material.EnableKeyword("_EMISSION");
            material.enableInstancing = true;
            return SaveMaterial(name, material);
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        public static void EnsureCoinPrefabs(bool rebuild)
        {
            if (!rebuild && AssetDatabase.LoadAssetAtPath<GameObject>(Coin1Prefab) && AssetDatabase.LoadAssetAtPath<GameObject>(Coin5Prefab)) return;
            if (!AssetDatabase.IsValidFolder(PrefabsDir)) AssetDatabase.CreateFolder(Root, "Prefabs");
            var gold = CoinMaterial("M_PisoGold", new Color(1f, 0.8f, 0.16f), 0.9f, 0.78f, new Color(0.9f, 0.62f, 0.1f));
            var goldDark = CoinMaterial("M_PisoGoldDark", new Color(0.86f, 0.6f, 0.12f), 0.9f, 0.7f, new Color(0.45f, 0.28f, 0.05f));
            var silver = CoinMaterial("M_PisoSilver", new Color(0.88f, 0.9f, 0.95f), 0.95f, 0.85f, new Color(0.18f, 0.2f, 0.24f));
            var beacon = CoinMaterial("M_PisoBeacon", new Color(1f, 0.85f, 0.25f, 0.35f), 0f, 0f, new Color(1.6f, 1.2f, 0.3f), true);
            var arrow = CoinMaterial("M_TutorialArrow", new Color(1f, 0.32f, 0.62f), 0f, 0.4f, new Color(0.6f, 0.1f, 0.3f));
            BuildCoin(Coin1Prefab, 1, 0.62f, gold, goldDark, gold, beacon, arrow);
            BuildCoin(Coin5Prefab, 5, 0.9f, gold, goldDark, silver, beacon, arrow);
        }

        static void BuildCoin(string path, int value, float diameter, Material face, Material detail, Material rim, Material beaconMaterial, Material arrowMaterial)
        {
            var root = new GameObject(value >= 5 ? "Coin_5Piso" : "Coin_1Piso");
            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = value >= 5 ? 1.3f : 1.05f;
            trigger.center = Vector3.up * 0.9f;
            var spin = new GameObject("Spin").transform;
            spin.SetParent(root.transform, false);
            spin.localPosition = Vector3.up * 0.9f;
            float thick = 0.06f;
            Prim(PrimitiveType.Cylinder, "Rim", spin, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(diameter, thick * 0.5f, diameter), rim);
            Prim(PrimitiveType.Cylinder, "Face", spin, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(diameter * 0.84f, thick * 0.55f, diameter * 0.84f), face);
            var front = Text3D.Create("PisoText", spin, value >= 5 ? "5 PISO" : "PISO", value >= 5 ? 1.5f : 1.25f, new Color(0.55f, 0.35f, 0.05f), new Color(1f, 0.92f, 0.6f), 1, 0.004f, true);
            front.transform.localPosition = new Vector3(0f, 0f, -thick * 0.6f);
            front.transform.localRotation = Quaternion.identity;
            var sun = new GameObject("Sun").transform;
            sun.SetParent(spin, false);
            sun.localPosition = new Vector3(0f, 0f, thick * 0.6f);
            Prim(PrimitiveType.Cylinder, "SunDisc", sun, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(diameter * 0.3f, 0.01f, diameter * 0.3f), detail);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                Vector3 dir = Quaternion.Euler(0f, 0f, a) * Vector3.up;
                Prim(PrimitiveType.Cube, "Ray", sun, dir * diameter * 0.27f, Quaternion.Euler(0f, 0f, a), new Vector3(diameter * 0.05f, diameter * 0.14f, 0.012f), detail);
            }
            var beacon = Prim(PrimitiveType.Cylinder, "Beacon", root.transform, Vector3.up * 4f, Quaternion.identity, new Vector3(0.18f, 4f, 0.18f), beaconMaterial).transform;
            beacon.gameObject.SetActive(false);
            var arrow = new GameObject("TutorialArrow").transform;
            arrow.SetParent(root.transform, false);
            arrow.localPosition = Vector3.up * 2.4f;
            Prim(PrimitiveType.Cube, "Shaft", arrow, Vector3.up * 0.45f, Quaternion.identity, new Vector3(0.16f, 0.6f, 0.16f), arrowMaterial);
            Prim(PrimitiveType.Cube, "HeadL", arrow, new Vector3(-0.12f, 0.05f, 0f), Quaternion.Euler(0f, 0f, 45f), new Vector3(0.14f, 0.42f, 0.14f), arrowMaterial);
            Prim(PrimitiveType.Cube, "HeadR", arrow, new Vector3(0.12f, 0.05f, 0f), Quaternion.Euler(0f, 0f, -45f), new Vector3(0.14f, 0.42f, 0.14f), arrowMaterial);
            arrow.gameObject.SetActive(false);
            var coin = root.AddComponent<CoinCollectible>();
            coin.value = value;
            coin.spin = spin;
            coin.spinSpeed = value >= 5 ? 90f : 120f;
            coin.beacon = beacon;
            coin.tutorialArrow = arrow;
            UpgradeCoinRoot(root, new System.Text.StringBuilder()); // bigger, raised, sparkling coin (see LaneLayout)
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        public static GameObject SpawnCoin(Vector3 position, Transform parent, int value)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(value >= 5 ? Coin5Prefab : Coin1Prefab);
            if (!asset) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.position = position;
            return go;
        }

        public static int PlaceCoinGroups(Transform parent, TrackPath path, float from, float to, int groups, float halfWidth, int seed, System.Func<Vector3, bool> skip = null, int perGroup = 3)
        {
            var random = new System.Random(seed);
            int placed = 0;
            float span = Mathf.Max(1f, to - from);
            for (int g = 0; g < groups; g++)
            {
                float d = from + span * (g + 0.5f) / groups;
                float lateral = (g % 3 - 1) * halfWidth * 0.45f + (float)(random.NextDouble() - 0.5) * halfWidth * 0.15f;
                float[] nudges = { 0f, 4f, -4f, 8f, -8f, 12f };
                foreach (var nudge in nudges)
                {
                    bool clear = true;
                    var positions = new List<Vector3>();
                    for (int i = 0; i < perGroup; i++)
                    {
                        float dd = d + nudge + i * 2.3f;
                        if (path.closed) dd = Mathf.Repeat(dd, path.Length);
                        else dd = Mathf.Clamp(dd, 0f, path.Length);
                        Vector3 p = path.Sample(dd, out Vector3 f);
                        Vector3 pos = p + path.Right(f) * lateral;
                        if (skip != null && skip(pos))
                        {
                            clear = false;
                            break;
                        }
                        positions.Add(pos);
                    }
                    if (!clear) continue;
                    foreach (var pos in positions) if (SpawnCoin(pos, parent, 1)) placed++;
                    break;
                }
            }
            return placed;
        }

        public static MessageTrigger PlaceMessageTrigger(Transform parent, TrackPath path, float distance, float halfWidth, string conversation, string prompt, bool reverse = false, bool important = false)
        {
            Vector3 p = path.Sample(distance, out Vector3 f);
            var go = new GameObject("MessageTrigger_" + (string.IsNullOrEmpty(conversation) ? "Prompt" : conversation));
            go.transform.SetParent(parent, false);
            go.transform.position = p;
            go.transform.rotation = Quaternion.LookRotation(Flat(reverse ? -f : f));
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.up * 2f;
            box.size = new Vector3(halfWidth * 2f + 3f, 5f, 2f);
            var trigger = go.AddComponent<MessageTrigger>();
            trigger.conversationId = conversation;
            trigger.prompt = prompt;
            trigger.important = important;
            return trigger;
        }

        static DialogueData.Entry FromNena(string filipino, string english) => new DialogueData.Entry(MessengerNena, filipino, english);

        static DialogueData.Entry FromTito(string filipino, string english) => new DialogueData.Entry(MessengerTito, filipino, english);

        public static void WriteMessages()
        {
            var data = AssetDatabase.LoadAssetAtPath<DialogueData>(ResourcesDir + "/DialogueData.asset");
            if (!data) return;
            var nenaPortrait = data.PortraitFor(StoryObjectives.NenaName);
            var titoPortrait = data.PortraitFor(StoryObjectives.TitoName);
            if (nenaPortrait) data.SetPortrait(MessengerNena, nenaPortrait);
            if (titoPortrait) data.SetPortrait(MessengerTito, titoPortrait);
            int r1 = LevelCatalog.Get(1).Required;
            int r2 = LevelCatalog.Get(2).Required;
            int r3 = LevelCatalog.Get(3).Required;
            int r4 = LevelCatalog.Get(4).Required;
            int r5 = LevelCatalog.Get(5).Required;
            string p = CoinWallet.Symbol;
            data.SetConversation("Msg_L1_Start", new[]
            {
                FromNena("{player}! Hinihintay ka namin dito sa barangay. Kailangan natin ng pinipig para sa Halo-Halo. Kolektahin mo ang " + r1 + "!", "{player}! We're waiting for you here at the barangay. We need pinipig for the Halo-Halo. Collect " + r1 + "!"),
                FromNena("Dumaan ka sa lahat ng checkpoint at tumawid sa finish bago maubos ang oras.", "Pass every checkpoint and cross the finish before time runs out.")
            });
            data.SetConversation("Msg_L1_Coins", new[]
            {
                FromNena("Kailangan din natin ng yelo at gatas, at hindi 'yan libre! Kunin mo ang mga piso sa daan. " + CoinWallet.FinalCost + " piso ang kailangan natin.", "We also need shaved ice and milk, and they aren't free! Grab the piso coins on the road. We need " + CoinWallet.FinalCost + " pesos.")
            });
            data.SetConversation("Msg_L1_Hint", new[] { FromTito("Ingat sa mga kalabaw at manok sa daan!", "Watch out for the carabaos and chickens on the road!") });
            data.SetConversation("Msg_L2_Start", new[]
            {
                FromNena("Ngayon, nata de coco sa baybayin! Huwag kalimutan ang mga piso, may " + p + "{coins} ka na.", "Now, nata de coco at the beach! Don't forget the coins, you already have " + p + "{coins}."),
                FromNena("Kolektahin mo ang " + r2 + " nata de coco. Ingat sa nahuhulog na niyog at sa mga lambat. Pumunta ka sa lagusan, tapos bumalik ka.", "Collect " + r2 + " nata de coco. Watch out for falling coconuts and nets. Drive to the tunnel, then come back.")
            });
            data.SetConversation("Msg_L2_Hint", new[] { FromTito("May shortcut sa tabing-dagat, pero mag-ingat sa mga bangka at lambat!", "There's a shortcut along the shore, but watch out for the boats and nets!") });
            data.SetConversation("Msg_L3_Start", new[]
            {
                FromNena("Mangga naman sa palengke! Ingat sa mga traysikel at kariton.", "Next, mangoes at the market! Watch out for the tricycles and pushcarts."),
                FromNena("Kolektahin mo ang " + r3 + " mangga bago maubos ang oras. Madulas ang basang daan sa palengke ng isda!", "Collect " + r3 + " mangoes before time runs out. The wet road by the fish market is slippery!")
            });
            data.SetConversation("Msg_L3_Hint", new[] { FromTito("May eskinita sa pagitan ng mga puwesto, mas mabilis doon!", "There's an alley between the stalls, it's faster that way!") });
            data.SetConversation("Msg_L3_Coins", new[] { FromNena("Maraming piso sa palengke, nakakalat sa tabi ng mga puwesto. Ingat sa mga traysikel!", "There are lots of coins in the market, scattered beside the stalls. Watch out for tricycles!") });
            data.SetConversation("Msg_L4_Start", new[]
            {
                FromNena("Ube at saging sa fiesta! Ilang piso na lang para sa yelo at gatas?", "Ube and bananas at the fiesta! How many more coins for the ice and milk?"),
                FromNena("May " + p + "{coins} ka na. " + p + CoinWallet.FinalCost + " ang kailangan natin. Kolektahin mo ang " + r4 + " ube!", "You have " + p + "{coins}. We need " + p + CoinWallet.FinalCost + ". Collect " + r4 + " ube!")
            });
            data.SetConversation("Msg_L4_Hint", new[] { FromTito("Maraming tao sa shortcut, dahan-dahan!", "Lots of people on the shortcut, go slowly!") });
            data.SetConversation("Msg_L5_Start", new[]
            {
                FromNena("Kumpleto na ang sangkap! Dumaan ka sa Halo-Halo shop para bumili ng yelo at gatas, tapos umuwi ka na sa barangay!", "All the ingredients are ready! Stop at the Halo-Halo shop to buy ice and milk, then come home to the barangay!"),
                FromNena("Kolektahin mo rin ang " + r5 + " saging. May " + p + "{coins} ka ngayon.", "Also collect " + r5 + " bananas. You have " + p + "{coins} right now.")
            });
            data.SetConversation("Msg_L5_Hint", new[] { FromTito("Nasa tabi ng daan ang Halo-Halo shop. Magmaneho ka papasok o i-click mo ito!", "The Halo-Halo shop is by the road. Drive in or click it!") });
            data.SetConversation("Msg_L5_ShopDone", new[] { FromNena("Ayan na! Umuwi ka na, hinihintay ka namin!", "There it is! Come home, we're waiting for you!") });
            data.SetConversation("Msg_L5_ShopShort", new[] { FromNena("Kulang pa tayo ng " + p + "{missing}! May mga piso pa sa paligid ng plaza.", "We're still short " + p + "{missing}! There are more coins around the plaza.") });
            string[] left = { "Apat", "Tatlo", "Dalawa", "Isa" };
            string[] leftEnglish = { "Four", "Three", "Two", "One" };
            for (int i = 1; i <= 4; i++)
                data.SetConversation("Msg_L" + i + "_Complete", new[] { FromNena("Galing mo, {player}! " + left[i - 1] + " na lang!", "Great job, {player}! " + leftEnglish[i - 1] + " more to go!") });
            data.SetConversation("Msg_L5_Complete", new[] { FromNena("Ang galing mo, {player}! Umuwi ka na, gagawa na tayo ng Halo-Halo!", "Amazing, {player}! Come home, let's make the Halo-Halo!") });
            foreach (var old in new[] { "L2_Nena_Intro", "L2_Nena_Repeat", "L2_Tito_First", "L2_Tito_Repeat", "L3_Nena_Intro", "L3_Nena_Repeat", "L3_Tito_First", "L3_Tito_Repeat" })
                data.conversations.RemoveAll(c => c != null && c.id == old);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
        }
    }
}
