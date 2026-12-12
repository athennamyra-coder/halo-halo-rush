using UnityEngine;

namespace HaloHaloRush
{
    public class PauseMenu3D : MonoBehaviour
    {
        Transform root;
        MenuNavigator3D navigator;
        float appear;
        bool open;

        public bool IsOpen => open;

        public static PauseMenu3D Create(LevelManager manager)
        {
            var rig = UIRig3D.Instance;
            var go = new GameObject("PauseMenu3D");
            go.transform.SetParent(rig.transform, false);
            var menu = go.AddComponent<PauseMenu3D>();
            menu.Build(manager, rig);
            return menu;
        }

        void Build(LevelManager manager, UIRig3D rig)
        {
            root = rig.CreateRoot("PauseRoot");
            root.SetParent(transform, true);
            UIPanels.Panel("Panel", root, new Vector2(5.2f, 4.6f), FiestaPalette.Purple);
            UIPanels.Bunting(root, 4.8f, 2.05f);
            var title = Text3D.Create("Title", root, "Paused", 9f, FiestaPalette.Yellow, FiestaPalette.Pink, 5, 0.02f, true);
            title.transform.localPosition = new Vector3(0f, 1.35f, -0.3f);

            navigator = gameObject.AddComponent<MenuNavigator3D>();
            var resume = Button3D.Create("Resume", root, "Resume", new Vector2(3.4f, 0.7f), FiestaPalette.Green);
            resume.transform.localPosition = new Vector3(0f, 0.45f, -0.3f);
            resume.OnClick = manager.TogglePause;
            var restart = Button3D.Create("Restart", root, "Restart Level", new Vector2(3.4f, 0.7f), FiestaPalette.Orange);
            restart.transform.localPosition = new Vector3(0f, -0.45f, -0.3f);
            restart.OnClick = manager.RestartLevel;
            var menu = Button3D.Create("Menu", root, "Back to Barangay", new Vector2(3.4f, 0.7f), FiestaPalette.Pink);
            menu.transform.localPosition = new Vector3(0f, -1.35f, -0.3f);
            menu.OnClick = manager.GoToMenu;
            navigator.SetButtons(new[] { resume, restart, menu });
            navigator.OnBack = manager.TogglePause;
            MeshFactory.SetLayerRecursive(gameObject, UIRig3D.Layer);
            gameObject.SetActive(false);
        }

        public void Show(bool show)
        {
            open = show;
            gameObject.SetActive(show);
            if (show)
            {
                appear = 0f;
                GameAudio.Play(Sfx.Whoosh, 0.6f);
            }
        }

        void Update()
        {
            appear = Mathf.MoveTowards(appear, 1f, Time.unscaledDeltaTime * 4f);
            float eased = 1f - Mathf.Pow(1f - appear, 3f);
            root.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, eased);
            root.localRotation = Quaternion.Euler(Mathf.Lerp(-40f, 0f, eased), Mathf.Sin(Time.unscaledTime * 0.8f) * 3f, 0f);
        }
    }
}
