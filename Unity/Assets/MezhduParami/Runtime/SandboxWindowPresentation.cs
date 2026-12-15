using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MezhduParami
{
    public sealed class SandboxWindowPresentation : MonoBehaviour
    {
        public RectTransform Window;
        public TMP_Text Title, Body;
        public Button[] Choices;
        public Button CloseButton;

        public void Apply(bool shop, bool inventory)
        {
            float width = shop ? 640 : inventory ? 720 : 700;
            float height = shop ? 400 : inventory ? 480 : 500;
            Window.sizeDelta = new Vector2(width, height);
            Place(Title.rectTransform, 20, 16, shop ? 366 : width - 40, 34);
            Place(Body.rectTransform, 20, 65, width - 40, 158);
            for (int i = 0; i < Choices.Length; i++)
                Place((RectTransform)Choices[i].transform, shop ? width - 120 : 20,
                    shop ? 78 + i * 52 : 236 + i * 38, shop ? 100 : width - 40, shop ? 30 : 34);
            Place((RectTransform)CloseButton.transform, (width - 230) / 2, height - 46, 230, 32);
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
