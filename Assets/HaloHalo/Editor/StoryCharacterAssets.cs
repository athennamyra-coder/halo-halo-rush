using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaloHaloRush.EditorTools
{
    public static partial class Level1Assets
    {
        const string TitoFolder = Folder + "/mrcowboy-boy-modelo-3d";
        public const string TitoObj = TitoFolder + "/0GFTSVN2ACMV2SWXZL4N96O2X.obj";
        const string TitaFolder = Folder + "/female-star-wars-themed-avatar";
        public const string TitaGlb = TitaFolder + "/Tita.glb";
        const string TitaTextures = TitaFolder + "/Textures";
        public const string TitoPrefab = Generated + "/TitoBerto.prefab";
        public const string TitaPrefab = Generated + "/TitaNena.prefab";

        static readonly string[] BannedPropWords = { "gun", "pistol", "rifle", "holster", "blaster", "saber", "sword", "knife", "weapon", "blade", "lightsaber", "logo" };
        static readonly string[] TitoHeadParts = { "head", "hair", "eyes", "eyebrows", "mouth" };

        public static readonly List<string> RemovedParts = new List<string>();

        public static void PrepareStoryCharacters()
        {
            EnsureFolder(Generated + "/Materials");
            EnsureFolder(Generated + "/Meshes");
            RemovedParts.Clear();
            PrepareTito();
            PrepareTita();
            AssetDatabase.SaveAssets();
        }

        static void StripBannedParts(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t || t == root.transform) continue;
                string n = t.name.ToLowerInvariant();
                foreach (var word in BannedPropWords)
                {
                    if (!n.Contains(word)) continue;
                    RemovedParts.Add(root.name + "/" + t.name);
                    Object.DestroyImmediate(t.gameObject);
                    break;
                }
            }
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        }

        static Bounds RendererBounds(GameObject go, System.Func<Renderer, bool> filter = null)
        {
            bool any = false;
            var bounds = new Bounds();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (filter != null && !filter(r)) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return bounds;
        }

        static void FitToGround(Transform root, Transform model, float height)
        {
            var bounds = RendererBounds(model.gameObject);
            float scale = height / Mathf.Max(0.01f, bounds.size.y);
            model.localScale *= scale;
            bounds = RendererBounds(model.gameObject);
            Vector3 offset = new Vector3(root.position.x - bounds.center.x, root.position.y - bounds.min.y, root.position.z - bounds.center.z);
            model.position += offset;
        }

        static string TitoPart(Renderer r)
        {
            var pieces = r.name.Split('_');
            return pieces.Length >= 3 ? pieces[2].ToLowerInvariant() : r.name.ToLowerInvariant();
        }

        static void PrepareTito()
        {
            var importer = AssetImporter.GetAtPath(TitoObj) as ModelImporter;
            if (!importer)
            {
                Debug.LogWarning("Halo-Halo Rush: Tito Berto model missing at " + TitoObj);
                return;
            }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.importCameras || importer.importLights || importer.addCollider || importer.importNormals != ModelImporterNormals.Calculate)
            {
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalSmoothingAngle = 70f;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.addCollider = false;
                importer.SaveAndReimport();
            }

            var hair = ConfigureTexture(TitoFolder + "/hair_d.png", false, 1024, true);
            var materials = new Dictionary<string, Material>
            {
                { "pants", MakeLit("Tito_Pants", ConfigureTexture(TitoFolder + "/nathan_pants_d.png", false, 1024), null, 0.15f, false, false, new Color(0.62f, 0.5f, 0.38f)) },
                { "hands", MakeLit("Tito_Skin", ConfigureTexture(TitoFolder + "/nathan_arms_d.png", false, 1024), null, 0.3f, false, false, Color.white) },
                { "mouth", MakeLit("Tito_Teeth", ConfigureTexture(TitoFolder + "/nathan_teeth_d.png", false, 512), null, 0.4f, false, false, Color.white) },
                { "head", MakeLit("Tito_Face", ConfigureTexture(TitoFolder + "/nathan_face_d.png", false, 2048), null, 0.3f, false, false, Color.white) },
                { "eyebrows", MakeLit("Tito_Eyebrows", hair, null, 0.1f, true, true, Color.white) },
                { "hair", MakeLit("Tito_Hair", hair, null, 0.2f, true, true, Color.white) },
                { "feet", MakeLit("Tito_Shoes", ConfigureTexture(TitoFolder + "/color_204-204-204.jpg", false, 64), null, 0.2f, false, false, new Color(0.45f, 0.3f, 0.18f)) },
                { "eyes", MakeLit("Tito_Eyes", ConfigureTexture(TitoFolder + "/nathan_eyes_d.png", false, 1024), null, 0.8f, false, false, Color.white) },
                { "shirt", MakeLit("Tito_Shirt", ConfigureTexture(TitoFolder + "/nathan_shirt_d.png", false, 1024), null, 0.15f, false, false, new Color(0.55f, 0.85f, 1.1f)) },
                { "longsleeve", MakeLit("Tito_Sleeves", ConfigureTexture(TitoFolder + "/color_204-204-204.jpg", false, 64), null, 0.15f, false, false, new Color(1f, 0.96f, 0.85f)) }
            };
            var straw = MakeLit("Tito_Salakot", null, null, 0.2f, false, true, new Color(0.86f, 0.68f, 0.36f));

            var root = new GameObject("TitoBerto");
            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(TitoObj);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model";
            model.transform.SetParent(body, false);
            model.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            StripBannedParts(model);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (materials.TryGetValue(TitoPart(r), out var material)) r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            FitToGround(root.transform, model.transform, CharacterHeightFitter.TitoHeight);

            var headBounds = RendererBounds(model, r => TitoPart(r) == "head");
            var hairBounds = RendererBounds(model, r => TitoPart(r) == "hair");
            var pivot = new GameObject("HeadPivot").transform;
            pivot.SetParent(body, false);
            pivot.position = new Vector3(headBounds.center.x, headBounds.min.y + headBounds.size.y * 0.1f, headBounds.center.z - headBounds.size.z * 0.1f);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
                if (System.Array.IndexOf(TitoHeadParts, TitoPart(r)) >= 0) r.transform.SetParent(pivot, true);

            var hat = new GameObject("Salakot");
            hat.transform.SetParent(pivot, false);
            hat.transform.position = new Vector3(hairBounds.center.x, hairBounds.max.y - hairBounds.size.y * 0.32f, hairBounds.center.z);
            hat.transform.rotation = Quaternion.Euler(-6f, 0f, 0f);
            hat.AddComponent<MeshFilter>().sharedMesh = SaveMesh(Salakot(0.3f, 0.17f, 28), "Tito_Salakot");
            var hatRenderer = hat.AddComponent<MeshRenderer>();
            hatRenderer.sharedMaterial = straw;

            var portrait = new GameObject("PortraitAnchor").transform;
            portrait.SetParent(pivot, false);
            portrait.position = new Vector3(headBounds.center.x, headBounds.center.y + headBounds.size.y * 0.12f, headBounds.center.z);
            portrait.rotation = Quaternion.identity;

            var character = root.AddComponent<StoryCharacter>();
            character.body = body;
            character.head = pivot;
            character.portraitAnchor = portrait;
            character.strollRadius = 0f;
            character.headYawLimit = 60f;
            character.headPitchLimit = 22f;
            character.fillLightIntensity = 1.1f;

            var titoFitter = root.AddComponent<CharacterHeightFitter>();
            titoFitter.model = body;
            titoFitter.targetHeight = CharacterHeightFitter.TitoHeight;
            titoFitter.FitHeight();
            PrefabUtility.SaveAsPrefabAsset(root, TitoPrefab);
            Object.DestroyImmediate(root);
        }

        static Texture2D ConfigureHighQuality(string path, bool normal)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) return null;
            bool dirty = false;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type) { importer.textureType = type; dirty = true; }
            if (!normal && !importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (importer.maxTextureSize < 4096) { importer.maxTextureSize = 4096; dirty = true; }
            if (importer.textureCompression != TextureImporterCompression.CompressedHQ) { importer.textureCompression = TextureImporterCompression.CompressedHQ; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter) { importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter; dirty = true; }
            if (importer.anisoLevel < 8) { importer.anisoLevel = 8; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            if (importer.streamingMipmaps) { importer.streamingMipmaps = false; dirty = true; }
            if (!importer.ignoreMipmapLimit) { importer.ignoreMipmapLimit = true; dirty = true; }
            if (importer.alphaSource != TextureImporterAlphaSource.None && !normal) { importer.alphaSource = TextureImporterAlphaSource.None; dirty = true; }
            if (dirty) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material TitaMaterial(string name, string albedo, string normal, float roughness, float metallic = 0f, bool doubleSided = false, int queueOffset = 0)
        {
            var a = ConfigureHighQuality(TitaTextures + "/" + albedo, false);
            var n = string.IsNullOrEmpty(normal) ? null : ConfigureHighQuality(TitaTextures + "/" + normal, true);
            var material = MakeLit(name, a, n, 1f - roughness, false, doubleSided, Color.white, 1f, null, metallic);
            material.SetTextureScale("_BaseMap", new Vector2(1f, -1f));
            material.SetTextureOffset("_BaseMap", new Vector2(0f, 1f));
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.DisableKeyword("_ALPHATEST_ON");
            material.SetFloat("_EnvironmentReflections", 1f);
            material.renderQueue = (int)RenderQueue.Geometry + queueOffset;
            EditorUtility.SetDirty(material);
            return material;
        }

        static void PrepareTita()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(TitaGlb);
            if (!asset)
            {
                Debug.LogWarning("Halo-Halo Rush: Tita Nena model missing at " + TitaGlb + ". Install com.unity.cloud.gltfast to import .glb files.");
                return;
            }
            var materials = new Dictionary<string, Material>
            {
                { "Wolf3D_Eye", TitaMaterial("Tita_Eye", "1604398722-eye1.jpeg", null, 0.35f, 0f, false, 2) },
                { "Wolf3D_Body", TitaMaterial("Tita_Body", "body_texture.jpeg", "Wolf3D-f-fullbody-N.jpeg", 0.55f) },
                { "Wolf3D_Hair", TitaMaterial("Tita_Hair", "hair_color.jpeg", "hair-69-N.jpeg", 0.57f, 0.29f, true, 1) },
                { "Wolf3D_Skin", TitaMaterial("Tita_Face", "face_texture.jpeg", null, 0.7f) },
                { "Wolf3D_Outfit_Bottom", TitaMaterial("Tita_Patadyong", "Tita_Patadyong.png", "Outfit_bottom-N.jpeg", 0.9f) },
                { "Wolf3D_Outfit_Footwear", TitaMaterial("Tita_Sandals", "Outfit_footwear-D.jpeg", "Outfit_footwear-N.jpeg", 0.8f, 0.2f) },
                { "Wolf3D_Outfit_Top", TitaMaterial("Tita_Dress", "Tita_Dress.png", "Outfit_top-N.jpeg", 0.9f) },
                { "Wolf3D_Teeth", TitaMaterial("Tita_Teeth", "Wolf3D_Teeth.jpeg", null, 0.6f) }
            };

            var root = new GameObject("TitaNena");
            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            var instance = PrefabUtility.InstantiatePrefab(asset) as GameObject;
            if (!instance) instance = Object.Instantiate(asset);
            if (PrefabUtility.IsPartOfPrefabInstance(instance)) PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = "Model";
            instance.transform.SetParent(body, false);
            StripBannedParts(instance);
            foreach (var animator in instance.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(animator);
            foreach (var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string key = skin.sharedMaterial ? skin.sharedMaterial.name.Replace(" (Instance)", "") : skin.name;
                if (materials.TryGetValue(key, out var material)) skin.sharedMaterial = material;
                else Debug.LogWarning("Halo-Halo Rush: no URP material mapped for " + skin.name + " (" + key + ")");
                bool faceArea = skin.name == "Wolf3D_Head" || skin.name == "Wolf3D_Hair" || skin.name.StartsWith("Eye") || skin.name == "Wolf3D_Teeth";
                skin.shadowCastingMode = faceArea ? ShadowCastingMode.Off : ShadowCastingMode.On;
                skin.receiveShadows = !faceArea;
                skin.updateWhenOffscreen = true;
                skin.quality = SkinQuality.Bone4;
            }
            FitToGround(root.transform, instance.transform, CharacterHeightFitter.TitaHeight);

            var t = instance.transform;
            var hips = FindChild(t, "Hips");
            var character = root.AddComponent<StoryCharacter>();
            character.body = body;
            character.neck = FindChild(t, "Neck");
            character.head = FindChild(t, "Head");
            character.leftArm = FindChild(t, "LeftArm");
            character.leftForeArm = FindChild(t, "LeftForeArm");
            character.leftHand = FindChild(t, "LeftHand");
            character.rightArm = FindChild(t, "RightArm");
            character.rightForeArm = FindChild(t, "RightForeArm");
            character.rightHand = FindChild(t, "RightHand");
            character.headYawLimit = 60f;
            character.headPitchLimit = 25f;
            character.strollRadius = 0f;

            var top = FindChild(t, "Wolf3D_Outfit_Top");
            var topRenderer = top ? top.GetComponent<Renderer>() : null;
            if (hips && topRenderer)
            {
                var dress = topRenderer.bounds;
                float waist = root.transform.position.y + CharacterHeightFitter.TitaHeight * 0.56f;
                float hem = Mathf.Max(dress.min.y + 0.06f, root.transform.position.y + CharacterHeightFitter.TitaHeight * 0.36f);
                var apronMaterial = MakeLit("Tita_Apron", null, null, 0.25f, false, true, new Color(1f, 0.98f, 0.92f));
                var trimMaterial = MakeLit("Tita_ApronTrim", null, null, 0.3f, false, true, new Color(1f, 0.82f, 0.15f));
                var apron = new GameObject("Apron").transform;
                apron.SetParent(hips, true);
                apron.position = new Vector3(dress.center.x, (waist + hem) * 0.5f, dress.center.z + dress.extents.z * 0.62f);
                apron.rotation = Quaternion.Euler(-7f, 0f, 0f);
                float apronHeight = waist - hem;
                var cloth = new GameObject("Cloth");
                cloth.transform.SetParent(apron, false);
                cloth.transform.localScale = new Vector3(1f / apron.lossyScale.x, 1f / apron.lossyScale.y, 1f / apron.lossyScale.z);
                cloth.AddComponent<MeshFilter>().sharedMesh = SaveMesh(MeshFactory.RoundedSlab(0.34f, apronHeight, 0.012f, 0.05f, 3), "Tita_Apron");
                cloth.AddComponent<MeshRenderer>().sharedMaterial = apronMaterial;
                var trim = new GameObject("Trim");
                trim.transform.SetParent(cloth.transform, false);
                trim.transform.localPosition = new Vector3(0f, 0f, 0.006f);
                trim.AddComponent<MeshFilter>().sharedMesh = SaveMesh(MeshFactory.RoundedSlab(0.38f, apronHeight + 0.04f, 0.008f, 0.06f, 3), "Tita_ApronTrim");
                trim.AddComponent<MeshRenderer>().sharedMaterial = trimMaterial;
                var band = new GameObject("Waistband");
                band.transform.SetParent(cloth.transform, false);
                band.transform.localPosition = new Vector3(0f, apronHeight * 0.5f, -0.004f);
                band.AddComponent<MeshFilter>().sharedMesh = SaveMesh(MeshFactory.RoundedSlab(0.42f, 0.035f, 0.016f, 0.012f, 2), "Tita_ApronBand");
                band.AddComponent<MeshRenderer>().sharedMaterial = trimMaterial;
            }

            if (character.head)
            {
                var face = FindChild(t, "Wolf3D_Head");
                var faceRenderer = face ? face.GetComponent<Renderer>() : null;
                var portrait = new GameObject("PortraitAnchor").transform;
                portrait.SetParent(character.head, true);
                Vector3 center = faceRenderer ? faceRenderer.bounds.center : character.head.position;
                portrait.position = center + Vector3.up * 0.02f;
                portrait.rotation = Quaternion.identity;
                character.portraitAnchor = portrait;
                character.faceMesh = faceRenderer as SkinnedMeshRenderer;
                var teeth = FindChild(t, "Wolf3D_Teeth");
                character.teethMesh = teeth ? teeth.GetComponent<SkinnedMeshRenderer>() : null;
            }
            character.fillLightIntensity = 1.4f;

            var titaFitter = root.AddComponent<CharacterHeightFitter>();
            titaFitter.model = body;
            titaFitter.targetHeight = CharacterHeightFitter.TitaHeight;
            titaFitter.FitHeight();
            PrefabUtility.SaveAsPrefabAsset(root, TitaPrefab);
            Object.DestroyImmediate(root);
        }

        static Transform FindChild(Transform root, string name)
        {
            foreach (var c in root.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = Generated + "/Meshes/" + name + ".asset";
            mesh.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Mesh Salakot(float radius, float height, int segments)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float slope = Mathf.Atan2(height, radius);
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 normal = (dir * Mathf.Sin(slope) + Vector3.up * Mathf.Cos(slope)).normalized;
                vertices.Add(Vector3.up * height);
                normals.Add(normal);
                uvs.Add(new Vector2(i / (float)segments, 1f));
                vertices.Add(dir * radius * 0.55f + Vector3.up * height * 0.45f);
                normals.Add(normal);
                uvs.Add(new Vector2(i / (float)segments, 0.55f));
                vertices.Add(dir * radius);
                normals.Add(normal);
                uvs.Add(new Vector2(i / (float)segments, 0f));
            }
            for (int i = 0; i < segments; i++)
            {
                int a = i * 3;
                int b = (i + 1) * 3;
                for (int ring = 0; ring < 2; ring++)
                {
                    triangles.Add(a + ring);
                    triangles.Add(b + ring);
                    triangles.Add(a + ring + 1);
                    triangles.Add(b + ring);
                    triangles.Add(b + ring + 1);
                    triangles.Add(a + ring + 1);
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
