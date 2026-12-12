using System.Collections.Generic;
using UnityEngine;

namespace HaloHaloRush
{
    public class HubPauseMenu3D : MonoBehaviour
    {
        HubManager manager;
        Transform page;
        MenuNavigator3D navigator;
        float appear;

        public static HubPauseMenu3D Create(HubManager manager)
        {
            var rig = UIRig3D.Instance;
            var go = new GameObject("HubPauseMenu3D");
            go.transform.SetParent(rig.transform, false);
            var menu = go.AddComponent<HubPauseMenu3D>();
            menu.manager = manager;
            menu.navigator = go.AddComponent<MenuNavigator3D>();
            menu.ShowMain();
            return menu;
        }

        Transform NewPage(string name)
        {
            if (page) Destroy(page.gameObject);
            page = UIRig3D.Instance.CreateRoot(name);
            page.SetParent(transform, true);
            page.localPosition += Vector3.back * 0.4f;
            appear = 0f;
            return page;
        }

        void ShowMain()
        {
            var root = NewPage("PausePage");
            var frame = UIPanels.Panel("Panel", root, new Vector2(4.6f, 4.8f), FiestaPalette.Purple);
            frame.localPosition = new Vector3(-2.3f, 0f, 0f);
            UIPanels.Bunting(frame, 4.2f, 2.15f);
            var title = Text3D.Create("Title", frame, "Paused", 8f, FiestaPalette.Yellow, FiestaPalette.Pink, 5, 0.02f, true);
            title.transform.localPosition = new Vector3(0f, 1.5f, -0.3f);
            var buttons = new List<Button3D>();
            string[] labels = { "Resume", "Rules", "History", "Main Menu" };
            Color[] colors = { FiestaPalette.Green, FiestaPalette.Cyan, FiestaPalette.Orange, FiestaPalette.Pink };
            System.Action[] actions = { manager.TogglePause, ShowRules, ShowHistory, manager.GoToMainMenu };
            for (int i = 0; i < labels.Length; i++)
            {
                var button = Button3D.Create(labels[i], frame, labels[i], new Vector2(3.2f, 0.64f), colors[i], 4.2f);
                button.transform.localPosition = new Vector3(0f, 0.55f - i * 0.82f, -0.3f);
                button.OnClick = actions[i];
                buttons.Add(button);
            }

            var card = UIPanels.Panel("ControlsCard", root, new Vector2(4.4f, 4.8f), FiestaPalette.Yellow);
            card.localPosition = new Vector3(2.4f, 0f, 0f);
            var heading = Text3D.Create("Heading", card, "Controls", 5.5f, FiestaPalette.Pink, FiestaPalette.Purple, 4, 0.015f, true);
            heading.transform.localPosition = new Vector3(0f, 1.75f, -0.3f);
            string controls =
                "<b>WASD / Arrows</b>  walk\n" +
                "<b>Shift</b>  run\n" +
                "<b>Space</b>  jump, again in the air to double jump\n" +
                "<b>C</b>  crouch and sneak\n" +
                "<b>Mouse</b>  look around\n" +
                "<b>Scroll</b>  zoom camera\n" +
                "<b>Q / E</b>  turn camera\n" +
                "<b>E</b>  enter a level door\n" +
                "<b>Esc</b>  pause";
            var body = Text3D.Create("Body", card, controls, 2.05f, FiestaPalette.Ink, FiestaPalette.Cream, 1, 0.005f, false, TMPro.TextAlignmentOptions.Left);
            body.SetWrapping(3.8f, 3.4f);
            body.transform.localPosition = new Vector3(0f, -0.25f, -0.25f);

            navigator.SetButtons(buttons);
            navigator.OnBack = manager.TogglePause;
            MeshFactory.SetLayerRecursive(gameObject, UIRig3D.Layer);
        }

        void ShowRules()
        {
            if (page) Destroy(page.gameObject);
            navigator.Clear();
            navigator.InputEnabled = false;
            RulesScreen3D.Show(null, true, "Back", () =>
            {
                navigator.InputEnabled = true;
                ShowMain();
            }, () =>
            {
                navigator.InputEnabled = true;
                ShowMain();
            });
        }

        void ShowHistory()
        {
            var root = NewPage("HistoryPage");
            var frame = UIPanels.Panel("Panel", root, new Vector2(8.6f, 4.9f), FiestaPalette.Green);
            var heading = Text3D.Create("Heading", frame, "Run History", 6f, FiestaPalette.Yellow, FiestaPalette.Green, 4, 0.02f, true);
            heading.transform.localPosition = new Vector3(0f, 1.85f, -0.3f);
            var runs = SaveSystem.History();
            if (runs.Count == 0)
            {
                var empty = Text3D.Create("Empty", frame, "No runs yet. Visit a glowing doorway to start!", 2.4f, FiestaPalette.Ink, FiestaPalette.Cream, 1, 0.006f, false);
                empty.transform.localPosition = new Vector3(0f, 0.2f, -0.25f);
            }
            for (int i = 0; i < Mathf.Min(runs.Count, 7); i++)
            {
                var run = runs[i];
                var info = LevelCatalog.Get(run.level);
                string result = run.won ? "<color=#1E8C3A>WIN " + run.stars + "/3</color>" : "<color=#D23A2A>LOSE</color>";
                string text = run.date + "   L" + run.level + " " + info.Title + "   " + result + "   " + IngredientInfo.Name(info.Ingredient) + " " + run.collected + "/" + run.required + "   " + SaveSystem.FormatTime(run.timeUsed);
                var row = Text3D.Create("Run" + i, frame, text, 1.6f, FiestaPalette.Ink, FiestaPalette.Cream, 1, 0.004f, false, TMPro.TextAlignmentOptions.Left);
                row.SetWidth(8f);
                row.transform.localPosition = new Vector3(0f, 1.15f - i * 0.38f, -0.25f);
            }
            var back = Button3D.Create("Back", frame, "Back", new Vector2(2.2f, 0.6f), FiestaPalette.Orange, 3.8f);
            back.transform.localPosition = new Vector3(0f, -1.95f, -0.3f);
            back.OnClick = ShowMain;
            navigator.SetButtons(new[] { back });
            navigator.OnBack = ShowMain;
            MeshFactory.SetLayerRecursive(gameObject, UIRig3D.Layer);
        }

        void Update()
        {
            if (!page) return;
            appear = Mathf.MoveTowards(appear, 1f, Time.unscaledDeltaTime * 4f);
            float eased = 1f - Mathf.Pow(1f - appear, 3f);
            page.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, eased);
            page.localRotation = Quaternion.Euler(Mathf.Lerp(-35f, 0f, eased), 0f, 0f);
        }
    }
}
