using System;
using System.Linq;
using UnityEngine;
using VampireService.Core;
using VampireService.Data.Enums;

namespace VampireService.Data
{
    [CreateAssetMenu(menuName = "Vampire Service/Riddle Phrase Bank")]
    public sealed class RiddlePhraseBank : ScriptableObject
    {
        [Serializable]
        private struct PlacePhrases
        {
            public District district;
            public TimeOfDay time;
            public string[] phrases;
        }

        [Serializable]
        private struct EmotionPhrases
        {
            public Emotion emotion;
            public string[] phrases;
        }

        [Serializable]
        private struct BloodTypePhrases
        {
            public BloodType bloodType;
            public string[] phrases;
        }

        [SerializeField]
        private PlacePhrases[] places;

        [SerializeField]
        private EmotionPhrases[] emotions;

        [SerializeField]
        private BloodTypePhrases[] bloodTypes;

        [SerializeField, TextArea]
        private string lineTemplate; // "{amount} of {place}, {emotion}, {bloodType}, {career}."

        public string LineTemplate => lineTemplate;

        public string PickPlacePhrase(District district, TimeOfDay time, IRandom rng)
        {
            var validPhrases = places
                .Where(p => p.district == district && p.time == time)
                .SelectMany(p => p.phrases ?? Array.Empty<string>())
                .ToArray();
            return Pick(validPhrases, rng, $"{time} {district}");
        }

        public string PickEmotionPhrase(Emotion emotion, IRandom rng)
        {
            var validPhrases = emotions
                .Where(p => p.emotion == emotion)
                .SelectMany(p => p.phrases ?? Array.Empty<string>())
                .ToArray();
            return Pick(validPhrases, rng, $"{emotion}");
        }

        public string PickBloodTypePhrase(BloodType type, IRandom rng)
        {
            var validPhrases = bloodTypes
                .Where(p => p.bloodType == type)
                .SelectMany(p => p.phrases ?? Array.Empty<string>())
                .ToArray();
            return Pick(validPhrases, rng, $"{type}");
        }

        private string Pick(string[] options, IRandom rng, string label)
        {
            if (options == null || options.Length == 0)
            {
                throw new InvalidOperationException($"{name}: {label} has no phrases.");
            }

            return options[rng.Range(0, options.Length)];
        }
    }
}
