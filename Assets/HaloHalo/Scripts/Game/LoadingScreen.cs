using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HaloHaloRush
{
    public class LoadingScreen : MonoBehaviour
    {
        public const float MinimumTime = 2.2f;

        static LoadingScreen instance;

        CanvasGroup group;
        TextMeshProUGUI line;
        TextMeshProUGUI english;
        Image bar;
        RectTransform kart;

        public static bool Busy => instance;

        public static void LoadLevel(LevelInfo level)
        {
            if (level == null) return;
            Load(level.SceneName, StoryLines.Travel(level.Number), StoryLines.TravelEnglish(level.Number));
        }

        public static void Load(string sceneName, string text, string englishText)
        {
            if (instance) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning("Scene " + sceneName + " is not in Build Settings. Run Halo-Halo Rush > Build Game.");
                return;
            }
            var canvas = UILayout.CreateCanvas("LoadingCanvas", 120);
            DontDestroyOnLoad(canvas.gameObject);
            instance = canvas.gameObject.AddComponent<LoadingScreen>();
            instance.Build(canvas, text, englishText);
            instance.StartCoroutine(instance.Run(sceneName));
        }

        void Build(Canvas canvas, string text, string englishText)
        {
            var back = UILayout.NewRect("Background", canvas.transform);
            UILayout.Stretch(back);
            var image = back.gameObject.AddComponent<Image>();
            image.color = new Color(0.98f, 0.62f, 0.3f);
            image.raycastTarget = true;
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var safe = UILayout.SafeArea(canvas);
            line = UILayout.Text(safe, "Line", text, 64f, Color.white, TextAlignmentOptions.Center, true, true);
            UILayout.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1500f, 110f));
            english = UILayout.Text(safe, "English", englishText, 32f, new Color(0.3f, 0.12f, 0.4f), TextAlignmentOptions.Center, false, true);
            UILayout.Place(english.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1400f, 60f));
            var track = UILayout.NewRect("Track", safe);
            UILayout.Place(track, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(900f, 26f));
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.sprite = MapSprites.Rounded;
            trackImage.type = Image.Type.Sliced;
            trackImage.color = new Color(0.3f, 0.12f, 0.4f, 0.6f);
            var fillRect = UILayout.NewRect("Fill", track);
            UILayout.Stretch(fillRect, 4f, 4f, 4f, 4f);
            bar = fillRect.gameObject.AddComponent<Image>();
            bar.sprite = MapSprites.Rounded;
            bar.type = Image.Type.Filled;
            bar.fillMethod = Image.FillMethod.Horizontal;
            bar.fillAmount = 0f;
            bar.color = new Color(1f, 0.86f, 0.2f);
            kart = UILayout.NewRect("Icon", track);
            UILayout.Place(kart, new Vector2(0f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(54f, 54f));
            var icon = kart.gameObject.AddComponent<Image>();
            icon.sprite = MapSprites.Star;
            icon.color = new Color(1f, 0.32f, 0.62f);
            icon.raycastTarget = false;
        }

        IEnumerator Run(string sceneName)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            CursorManager.OpenMenu(this);
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = t / 0.35f;
                yield return null;
            }
            group.alpha = 1f;
            var op = SceneManager.LoadSceneAsync(sceneName);
            op.allowSceneActivation = false;
            float shown = 0f;
            while (shown < MinimumTime || op.progress < 0.9f)
            {
                shown += Time.unscaledDeltaTime;
                float progress = Mathf.Min(Mathf.Clamp01(op.progress / 0.9f), shown / MinimumTime);
                SetProgress(progress);
                yield return null;
            }
            SetProgress(1f);
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            CursorManager.CloseMenu(this);
            t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - t / 0.4f;
                yield return null;
            }
            instance = null;
            Destroy(gameObject);
        }

        void SetProgress(float value)
        {
            bar.fillAmount = value;
            kart.anchorMin = new Vector2(value, 0.5f);
            kart.anchorMax = new Vector2(value, 0.5f);
            kart.localRotation = Quaternion.Euler(0f, 0f, -Time.unscaledTime * 120f);
        }
    }
}
