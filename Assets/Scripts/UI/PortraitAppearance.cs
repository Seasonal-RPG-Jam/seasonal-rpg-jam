using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace VampireService.UI
{
    [Serializable]
    public struct PortraitAppearance
    {
        public Sprite BodyBase;
        public Sprite Eyes;
        public Sprite Nose;
        public Sprite Cloths;
        public Sprite Hair;
        public Sprite Details;
    }
    
    public static class LayeredPortraitBinder
    {
        public static void ApplyPortrait(VisualElement portraitContainer, PortraitAppearance appearance)
        {
            if (portraitContainer == null) return;

            SetLayer(portraitContainer.Q<VisualElement>("Layer_Body"), appearance.BodyBase);
            SetLayer(portraitContainer.Q<VisualElement>("Layer_Eyes"), appearance.Eyes);
            SetLayer(portraitContainer.Q<VisualElement>("Layer_Nose"), appearance.Nose);
            SetLayer(portraitContainer.Q<VisualElement>("Layer_Cloths"), appearance.Cloths);
            SetLayer(portraitContainer.Q<VisualElement>("Layer_Hair"), appearance.Hair);
            SetLayer(portraitContainer.Q<VisualElement>("Layer_Details"), appearance.Details);
        }
        private static void SetLayer(VisualElement layer, Sprite sprite)
        {
            if (layer == null) return;

            if (sprite != null)
            {
                layer.style.backgroundImage = new StyleBackground(sprite);
                layer.style.display = DisplayStyle.Flex;
            }
            else
            {
                layer.style.backgroundImage = StyleKeyword.None;
                layer.style.display = DisplayStyle.None;
            }
        }
    }
}