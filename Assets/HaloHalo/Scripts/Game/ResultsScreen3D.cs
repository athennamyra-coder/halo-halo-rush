using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class ResultsScreen3D : MonoBehaviour
    {
        Transform root;
        float appear;
        readonly List<Transform> stars = new List<Transform>();
        readonly List<float> starTimes = new List<float>();

        public static ResultsScreen3D Show(LevelManager manager, bool won, int stars, string reason, float timeUsed, int collected)
        {
            var rig = UIRig3D.Instance;
            var go = new GameObject("Results3D");
            go.transform.SetParent(rig.transform, false);
            var screen = go.AddComponent<ResultsScreen3D>();
            screen.Build(manager, rig, won, stars, reason, timeUsed, collected);
            return screen;
        }

        void Build(LevelManager manager, UIRig3D rig, bool won, int starCount, string reason, float timeUsed, int collected)
        {
            var level = manager.Level;
            root = rig.CreateRoot("ResultsRoot");
            root.SetParent(transform, true);
            UIPanels.Panel("Panel", root, new Vector2(7.4f, 5.2f), won ? FiestaPalette.Green : FiestaPalette.Orange);
            UIPanels.Bunting(root, 7f, 2.35f);

            string titleText = won ? "Masarap! Level Clear!" : "Ay, Sayang!";
            var title = Text3D.Create("Title", root, titleText, 8f, won ? FiestaPalette.Yellow : FiestaPalette.Cream, won ? FiestaPalette.Pink : FiestaPalette.Purple, 5, 0.02f, true);
            title.transform.localPosition = new Vector3(0f, 1.6f, -0.3f);

            var subtitle = Text3D.Create("Reason", root, reason, 2.4f, FiestaPalette.Ink, FiestaPalette.Cream, 1, 0.006f, false);
            subtitle.SetWrapping(6.6f, 1f);
            subtitle.transform.localPosition = new Vector3(0f, 0.85f, -0.25f);

            var icon = HudController3D.CreateIcon(level.Ingredient, root, 0.6f);
            icon.localPosition = new Vector3(-2.2f, 0.1f, -0.5f);
            string stats = IngredientInfo.Name(level.Ingredient) + ": " + collected + "/" + level.Required + "     Time: " + SaveSystem.FormatTime(timeUsed);
            var statsText = Text3D.Create("Stats", root, stats, 2.6f, FiestaPalette.Ink, IngredientInfo.Color(level.Ingredient), 2, 0.008f, true);
            statsText.transform.localPosition = new Vector3(0.35f, 0.1f, -0.25f);

            string piso = "Piso collected: " + manager.Coins + "/" + manager.CoinTotal + (manager.AllCoins ? "   MASINOP!" : "") + "     Wallet: " + CoinWallet.Format(CoinWallet.Balance);
            var pisoText = Text3D.Create("Piso", root, piso, 2.2f, FiestaPalette.Ink, FiestaPalette.Yellow, 2, 0.008f, true);
            pisoText.transform.localPosition = new Vector3(0f, -0.38f, -0.25f);
            pisoText.SetWidth(6.6f);

            if (won)
            {
                for (int i = 0; i < 3; i++)
                {
                    var holder = new GameObject("StarHolder" + i).transform;
                    holder.SetParent(root, false);
                    holder.localPosition = new Vector3((i - 1) * 1.05f, -0.95f + (i == 1 ? 0.12f : 0f), -0.4f);
                    UIPanels.Star(holder, i < starCount, i == 1 ? 0.48f : 0.4f);
                    holder.localScale = Vector3.zero;
                    stars.Add(holder);
                    starTimes.Add(0.5f + i * 0.35f);
                }
                StartCoroutine(StarSounds(starCount));
            }

            var navigator = gameObject.AddComponent<MenuNavigator3D>();
            var buttons = new List<Button3D>();
            float y = -1.85f;
            var hub = Button3D.Create("Barangay", root, "Back to Barangay", new Vector2(3.2f, 0.66f), won ? FiestaPalette.Green : FiestaPalette.Pink, 4.2f);
            hub.OnClick = manager.GoToMenu;
            buttons.Add(hub);
            if (won && manager.HasNextLevel && SaveSystem.IsUnlocked(manager.Level.Number + 1))
            {
                var next = Button3D.Create("Next", root, "Next Level", new Vector2(2.6f, 0.66f), FiestaPalette.Pink, 4.2f);
                next.OnClick = manager.GoToNextLevel;
                buttons.Insert(0, next);
            }
            else if (won && manager.IsFinalLevel)
            {
                var home = Button3D.Create("Home", root, "Umuwi na!", new Vector2(2.6f, 0.66f), FiestaPalette.Pink, 4.2f);
                home.OnClick = manager.GoHome;
                buttons.Insert(0, home);
            }
            var retry = Button3D.Create("Retry", root, "Retry", new Vector2(2.2f, 0.66f), FiestaPalette.Orange, 4.2f);
            retry.OnClick = manager.RestartLevel;
            buttons.Add(retry);
            float spacing = buttons.Count > 2 ? 2.75f : 2.9f;
            for (int i = 0; i < buttons.Count; i++)
                buttons[i].transform.localPosition = new Vector3((i - (buttons.Count - 1) * 0.5f) * spacing, y, -0.3f);
            navigator.SetButtons(buttons);
            MeshFactory.SetLayerRecursive(gameObject, UIRig3D.Layer);
            GameAudio.Play(Sfx.Whoosh, 0.7f);
        }

        IEnumerator StarSounds(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForSecondsRealtime(i == 0 ? 0.5f : 0.35f);
                GameAudio.Play(Sfx.Star, 0.9f, 1f + i * 0.12f);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            appear = Mathf.MoveTowards(appear, 1f, dt * 2.5f);
            float eased = 1f - Mathf.Pow(1f - appear, 3f);
            root.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, eased);
            root.localRotation = Quaternion.Euler(Mathf.Lerp(50f, 0f, eased), Mathf.Sin(Time.unscaledTime * 0.7f) * 2.5f, 0f);
            for (int i = 0; i < stars.Count; i++)
            {
                starTimes[i] -= dt;
                float t = Mathf.Clamp01(-starTimes[i] * 3f);
                float overshoot = t < 1f ? Mathf.Sin(t * Mathf.PI * 0.5f) * 1.3f - (t > 0.6f ? (t - 0.6f) * 0.75f : 0f) : 1f;
                stars[i].localScale = Vector3.one * overshoot;
                stars[i].localRotation = Quaternion.Euler(0f, Time.unscaledTime * 40f + i * 30f, 0f);
            }
        }
    }
}
