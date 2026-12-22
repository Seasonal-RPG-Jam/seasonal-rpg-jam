using System;
using System.Collections.Generic;
using UnityEngine;
using VampireService.Data.Enums;
using VampireService.UI;

namespace VampireService.Dialogue
{
    [CreateAssetMenu(
        fileName = "CharacterPortraitBank",
        menuName = "Vampire Service/Character Portrait Bank"
    )]
    public class CharacterPortraitBankSO : ScriptableObject
    {
        [Serializable]
        public struct CharacterEntry
        {
            public string CharacterName; // Must match speaker name in .yarn (e.g., "Overlord", "Tutorial")

            [Header("Layered Portraits (Optional)")]
            public bool UseLayeredPortrait;
            public PortraitAppearance NeutralLayered;
            public PortraitAppearance HappyLayered;
            public PortraitAppearance AngryLayered;
            public PortraitAppearance SadLayered;

            [Header("Single Sprite Portraits (Fallback)")]
            public Sprite NeutralSprite;
            public Sprite HappySprite;
            public Sprite AngrySprite;
            public Sprite SadSprite;

            public PortraitAppearance GetLayered(Emotion emotion)
            {
                return emotion switch
                {
                    Emotion.Happy => HappyLayered.BodyBase != null ? HappyLayered : NeutralLayered,
                    Emotion.Angry => AngryLayered.BodyBase != null ? AngryLayered : NeutralLayered,
                    Emotion.Sad => SadLayered.BodyBase != null ? SadLayered : NeutralLayered,
                    _ => NeutralLayered,
                };
            }

            public Sprite GetSprite(Emotion emotion)
            {
                return emotion switch
                {
                    Emotion.Happy => HappySprite != null ? HappySprite : NeutralSprite,
                    Emotion.Angry => AngrySprite != null ? AngrySprite : NeutralSprite,
                    Emotion.Sad => SadSprite != null ? SadSprite : NeutralSprite,
                    _ => NeutralSprite,
                };
            }
        }

        [SerializeField]
        private List<CharacterEntry> _characters = new List<CharacterEntry>();

        public bool TryGetCharacter(string characterName, out CharacterEntry entry)
        {
            entry = default;
            if (string.IsNullOrEmpty(characterName))
                return false;

            foreach (var c in _characters)
            {
                if (c.CharacterName.Equals(characterName, StringComparison.OrdinalIgnoreCase))
                {
                    entry = c;
                    return true;
                }
            }
            return false;
        }
    }
}
